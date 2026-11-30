namespace Cenvo.Modules.Inventory.Contracts;

/// <param name="Serials">Serial numbers of the units (serial-tracked products: exactly one per base unit).</param>
public record SaleIssueLine(Guid ProductId, decimal BaseQuantity, IReadOnlyList<string>? Serials = null);

/// <summary>
/// Stock issue contract for every sales source (cafe POS, car wash, appliance sales).
/// Does not call SaveChanges — runs inside the source document's transaction (domain event handler).
/// </summary>
public interface ISaleStockIssuer
{
    Task IssueForSale(Guid branchId, string refType, Guid refId, string refCode, IEnumerable<SaleIssueLine> lines, CancellationToken ct);

    /// <summary>
    /// Goods returned by the customer come back into the branch's default warehouse at the cost they left with on the
    /// original sale (<paramref name="saleRefType"/>/<paramref name="saleRefId"/>). The return document is the new ref;
    /// cancel it with <see cref="CancelByRef"/>.
    /// </summary>
    Task ReturnFromSale(Guid branchId, string saleRefType, Guid saleRefId, string refType, Guid refId, string refCode,
        IEnumerable<SaleIssueLine> lines, CancellationToken ct);

    /// <summary>Cancels the sale issue for a source document → reversal entries, stock returned.</summary>
    Task CancelByRef(string refType, Guid refId, string reason, CancellationToken ct);
}
