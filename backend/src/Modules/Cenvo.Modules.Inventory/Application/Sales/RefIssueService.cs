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
    IDocumentNumberGenerator numbers)
{
    /// <returns>The posted document (null when nothing tracked stock), with the moving-average cost on each line.</returns>
    public async Task<StockDocument?> Issue(StockDocumentType type, Guid branchId, string refType, Guid refId, string refCode,
        IEnumerable<SaleIssueLine> lines, bool allowNegative, CancellationToken ct)
    {
        var merged = lines.GroupBy(l => l.ProductId)
            .Select(g => new SaleIssueLine(g.Key, g.Sum(l => l.BaseQuantity)))
            .Where(l => l.BaseQuantity != 0).ToList();
        var converter = await converters.Create(merged.Select(l => l.ProductId), ct);
        merged = merged.Where(l => converter.Product(l.ProductId).TrackStock).ToList();
        if (merged.Count == 0) return null;

        var now = DateTime.UtcNow;
        var warehouseId = await warehouses.DefaultWarehouseId(branchId, ct);
        var code = await numbers.Next(branchId, type.CodePrefix(), now, ct);
        var doc = StockDocument.CreateRefIssue(type, branchId, code, warehouseId, refType, refId, refCode, now);
        doc.Lines.AddRange(merged.Select(l => StockDocumentLine.Create(l.ProductId, null, l.BaseQuantity, l.BaseQuantity, 0, null)));
        db.Add(doc);

        var movements = await stock.Post(doc, merged.Select(l => new MovementRequest(warehouseId, l.ProductId, -l.BaseQuantity)),
            allowNegative, isReversal: false, ct);

        // Capture cost on the document line so reports don't need to recompute it.
        var costByProduct = movements.ToDictionary(m => m.ProductId, m => m.UnitCost);
        foreach (var line in doc.Lines) line.SetCost(costByProduct[line.ProductId]);
        return doc;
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
        }
    }
}
