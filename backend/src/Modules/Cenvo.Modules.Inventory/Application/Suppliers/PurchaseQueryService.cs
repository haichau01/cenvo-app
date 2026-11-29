namespace Cenvo.Modules.Inventory.Application.Suppliers;

public class PurchaseQueryService(AppDbContext db) : IPurchaseQuery
{
    public IQueryable<PurchaseTotal> PostedPurchases() =>
        db.Set<StockDocument>().AsNoTracking()
            .Where(d => d.Type == StockDocumentType.PurchaseReceipt && d.Status == DocumentStatus.Posted && d.SupplierId != null)
            .Select(d => new PurchaseTotal
            {
                SupplierId = d.SupplierId!.Value, DocumentId = d.Id, Code = d.Code, Date = d.Date, Amount = d.Lines.Sum(l => l.Amount),
            });

    public Task<Dictionary<Guid, SupplierName>> Suppliers(IEnumerable<Guid> ids, CancellationToken ct)
    {
        var list = ids.Distinct().ToList();
        return db.Set<Supplier>()
            .IgnoreQueryFilters() // only soft delete applies to suppliers (shared by every branch): old debts keep their name
            .AsNoTracking()
            .Where(s => list.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => new SupplierName(s.Id, s.Code, s.Name), ct);
    }
}
