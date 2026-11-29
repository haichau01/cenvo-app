using Cenvo.Modules.Inventory.Application.Warehouses;

namespace Cenvo.Modules.Inventory.Application.Sales;

/// <summary>
/// Posts and cancels the stock issues that other documents generate (sales, repair parts). Shared core of the issuer
/// contracts. Does not call SaveChanges.
/// </summary>
public class RefIssueService(
    AppDbContext db,
    StockService stock,
    WarehouseService warehouses,
    IUnitConverterFactory converters,
    SerialStockService serials,
    IDocumentNumberGenerator numbers)
{
    /// <returns>The posted document (null when nothing tracked stock), with the moving-average cost on each line.</returns>
    public async Task<StockDocument?> Issue(StockDocumentType type, Guid branchId, string refType, Guid refId, string refCode,
        IEnumerable<SaleIssueLine> lines, bool allowNegative, CancellationToken ct)
    {
        var (doc, merged) = await Create(type, branchId, refType, refId, refCode, lines, ct);
        if (doc == null) return null;

        await serials.TakeOut(doc, doc.WarehouseId, SerialStatus.Sold, ct);
        var movements = await stock.Post(doc, merged.Select(l => new MovementRequest(doc.WarehouseId, l.ProductId, -l.BaseQuantity)),
            allowNegative, isReversal: false, ct);

        // Capture cost on the document line so reports don't need to recompute it.
        var costByProduct = movements.ToDictionary(m => m.ProductId, m => m.UnitCost);
        foreach (var line in doc.Lines) line.SetCost(costByProduct[line.ProductId]);
        return doc;
    }

    /// <summary>Sale return: posts the goods back in at the cost each product left with on the original sale.</summary>
    public async Task Return(Guid branchId, string saleRefType, Guid saleRefId, string refType, Guid refId, string refCode,
        IEnumerable<SaleIssueLine> lines, CancellationToken ct)
    {
        var (doc, merged) = await Create(StockDocumentType.SaleReturn, branchId, refType, refId, refCode, lines, ct);
        if (doc == null) return;

        var saleCosts = await db.Set<StockDocumentLine>()
            .Where(l => db.Set<StockDocument>().Any(d => d.Id == l.DocumentId && d.Type == StockDocumentType.SaleIssue
                                                         && d.RefType == saleRefType && d.RefId == saleRefId
                                                         && d.Status == DocumentStatus.Posted))
            .GroupBy(l => l.ProductId)
            .Select(g => new { ProductId = g.Key, Cost = g.Max(l => l.UnitPrice) })
            .ToDictionaryAsync(x => x.ProductId, x => x.Cost, ct);
        foreach (var line in doc.Lines) line.SetCost(saleCosts.GetValueOrDefault(line.ProductId));

        await serials.TakeBack(doc, doc.WarehouseId, ct);
        await stock.Post(doc, merged.Select(l => new MovementRequest(doc.WarehouseId, l.ProductId, l.BaseQuantity,
            saleCosts.GetValueOrDefault(l.ProductId))), allowNegative: true, isReversal: false, ct);
    }

    /// <summary>Builds and adds a posted ref document for the stock-tracked lines (merged per product); null when none.</summary>
    private async Task<(StockDocument? Doc, List<SaleIssueLine> Lines)> Create(StockDocumentType type, Guid branchId,
        string refType, Guid refId, string refCode, IEnumerable<SaleIssueLine> lines, CancellationToken ct)
    {
        var merged = lines.GroupBy(l => l.ProductId)
            .Select(g => new SaleIssueLine(g.Key, g.Sum(l => l.BaseQuantity), g.SelectMany(l => l.Serials ?? []).ToList()))
            .Where(l => l.BaseQuantity != 0).ToList();
        var converter = await converters.Create(merged.Select(l => l.ProductId), ct);
        merged = merged.Where(l => converter.Product(l.ProductId).TrackStock).ToList();
        if (merged.Count == 0) return (null, merged);

        var now = DateTime.UtcNow;
        var warehouseId = await warehouses.DefaultWarehouseId(branchId, ct);
        var code = await numbers.Next(branchId, type.CodePrefix(), now, ct);
        var doc = StockDocument.CreateRefIssue(type, branchId, code, warehouseId, refType, refId, refCode, now);
        doc.Lines.AddRange(merged.Select(l => StockDocumentLine.Create(l.ProductId, null, l.BaseQuantity, l.BaseQuantity, 0, null,
            StockDocumentLine.CheckSerials(converter.Product(l.ProductId), l.BaseQuantity, l.Serials))));
        db.Add(doc);
        return (doc, merged);
    }

    public async Task CancelByRef(string refType, Guid refId, string reason, CancellationToken ct)
    {
        var docs = await db.Set<StockDocument>()
            .IgnoreQueryFilters() // cancel by source document, regardless of the currently selected branch
            .Where(d => d.RefType == refType && d.RefId == refId && d.Status == DocumentStatus.Posted)
            .ToListAsync(ct);
        foreach (var doc in docs)
        {
            doc.MarkCancelled(reason);
            await stock.Reverse(doc, ct);
            await serials.Revert(doc, ct);
        }
    }
}
