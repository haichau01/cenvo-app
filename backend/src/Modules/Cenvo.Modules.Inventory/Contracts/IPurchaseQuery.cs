namespace Cenvo.Modules.Inventory.Contracts;

/// <summary>Value of one posted purchase receipt from a supplier.</summary>
public record PurchaseTotal
{
    public required Guid SupplierId { get; init; }
    public required Guid DocumentId { get; init; }
    public required string Code { get; init; }
    public required DateTime Date { get; init; }
    public required decimal Amount { get; init; }
}

public record SupplierName(Guid Id, string Code, string Name);

/// <summary>
/// Purchases owed to suppliers, for the payables of the money book. Returns a query so the caller can aggregate in SQL;
/// branch-filtered like every stock document. Cancelled receipts are left out.
/// </summary>
public interface IPurchaseQuery
{
    IQueryable<PurchaseTotal> PostedPurchases();

    /// <summary>Names of suppliers (deleted ones included, so old debts still show a name).</summary>
    Task<Dictionary<Guid, SupplierName>> Suppliers(IEnumerable<Guid> ids, CancellationToken ct);
}
