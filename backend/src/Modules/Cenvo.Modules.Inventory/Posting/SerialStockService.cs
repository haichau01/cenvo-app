namespace Cenvo.Modules.Inventory.Posting;

/// <summary>
/// Moves serial-tracked units together with the stock ledger. Called by the posting strategies and the sale issuer;
/// does not call SaveChanges. Only document lines that carry serials are touched.
/// </summary>
public class SerialStockService(AppDbContext db, IUnitConverterFactory converters)
{
    /// <summary>Purchase receipt / opening balance: the serials enter the document's warehouse.</summary>
    public async Task Receive(StockDocument doc, CancellationToken ct)
    {
        var wanted = Wanted(doc);
        if (wanted.Count == 0) return;
        var existing = await Load(wanted, ct);
        var converter = await converters.Create(wanted.Select(w => w.ProductId), ct);
        var now = DateTime.UtcNow;
        foreach (var (productId, serialNo) in wanted)
        {
            if (!existing.TryGetValue((productId, serialNo), out var serial))
            {
                db.Add(StockSerial.Receive(doc.BranchId, productId, serialNo, doc.WarehouseId, doc, now));
                continue;
            }
            if (serial.Status != SerialStatus.Voided)
                throw new BusinessException(InventoryErrors.SerialAlreadyExists(converter.Product(productId).Name, serialNo));
            serial.MoveTo(SerialStatus.InStock, doc.WarehouseId, doc.BranchId, doc, now);
        }
    }

    /// <summary>Takes the document's serials out of <paramref name="warehouseId"/> (they must be in stock there).</summary>
    public async Task TakeOut(StockDocument doc, Guid warehouseId, SerialStatus status, CancellationToken ct)
    {
        foreach (var serial in await InStock(doc, warehouseId, ct))
            serial.MoveTo(status, null, serial.BranchId, doc, DateTime.UtcNow);
    }

    /// <summary>Transfer received: the units arrive in the destination warehouse and branch.</summary>
    public async Task Arrive(StockDocument doc, Warehouse destination, CancellationToken ct)
    {
        var wanted = Wanted(doc);
        if (wanted.Count == 0) return;
        foreach (var serial in (await Load(wanted, ct)).Values.Where(s => s.Status == SerialStatus.InTransit))
            serial.MoveTo(SerialStatus.InStock, destination.Id, destination.BranchId, doc, DateTime.UtcNow);
    }

    /// <summary>Sale return: the units come back into <paramref name="warehouseId"/>; they must be sold.</summary>
    public async Task TakeBack(StockDocument doc, Guid warehouseId, CancellationToken ct)
    {
        var wanted = Wanted(doc);
        if (wanted.Count == 0) return;
        var serials = await Load(wanted, ct);
        foreach (var key in wanted)
        {
            if (!serials.TryGetValue(key, out var serial) || serial.Status != SerialStatus.Sold)
                throw new BusinessException(InventoryErrors.SerialNotSold(key.SerialNo));
            serial.MoveTo(SerialStatus.InStock, warehouseId, doc.BranchId, doc, DateTime.UtcNow);
        }
    }

    /// <summary>Cancelled document: every serial it moved goes back to where it was before.</summary>
    public async Task Revert(StockDocument doc, CancellationToken ct)
    {
        var serials = await db.Set<StockSerial>()
            .IgnoreQueryFilters() // a received transfer moved the unit into another branch; the source document is known
            .Include(s => s.Events)
            .Where(s => s.Events.Any(e => e.DocumentId == doc.Id && !e.IsReverted))
            .ToListAsync(ct);
        foreach (var serial in serials) serial.Revert(doc.Id);
    }

    private async Task<List<StockSerial>> InStock(StockDocument doc, Guid warehouseId, CancellationToken ct)
    {
        var wanted = Wanted(doc);
        if (wanted.Count == 0) return [];
        var serials = await Load(wanted, ct);
        var missing = wanted.FirstOrDefault(key =>
            !serials.TryGetValue(key, out var s) || s.Status != SerialStatus.InStock || s.WarehouseId != warehouseId);
        if (missing != default)
        {
            var converter = await converters.Create([missing.ProductId], ct);
            throw new BusinessException(InventoryErrors.SerialNotInStock(converter.Product(missing.ProductId).Name, missing.SerialNo));
        }
        return wanted.Select(key => serials[key]).ToList();
    }

    private static List<(Guid ProductId, string SerialNo)> Wanted(StockDocument doc) =>
        doc.Lines.SelectMany(l => l.Serials.Select(s => (l.ProductId, s))).ToList();

    // Serials are unique across the chain (a unit received again must be found even when another branch holds it), and
    // the warehouse check is done by the caller → technical lookup without the branch filter.
    private async Task<Dictionary<(Guid ProductId, string SerialNo), StockSerial>> Load(
        List<(Guid ProductId, string SerialNo)> wanted, CancellationToken ct)
    {
        var productIds = wanted.Select(w => w.ProductId).Distinct().ToList();
        var serialNos = wanted.Select(w => w.SerialNo).Distinct().ToList();
        var rows = await db.Set<StockSerial>().IgnoreQueryFilters().Include(s => s.Events)
            .Where(s => productIds.Contains(s.ProductId) && serialNos.Contains(s.SerialNo))
            .ToListAsync(ct);
        return rows.ToDictionary(s => (s.ProductId, s.SerialNo));
    }
}
