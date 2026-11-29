namespace Cenvo.Modules.Inventory.Contracts;

/// <summary>Moving-average cost of one product taken out of stock (base unit).</summary>
public record IssuedCost(Guid ProductId, decimal BaseUnitCost);

/// <summary>
/// Internal-use issue for other modules (spare parts for a repair). Respects the branch's negative-stock policy.
/// Does not call SaveChanges: runs inside the source document's transaction.
/// </summary>
public interface IInternalStockIssuer
{
    /// <returns>Cost per issued product; products that do not track stock are left out.</returns>
    Task<IReadOnlyList<IssuedCost>> IssueForUse(Guid branchId, string refType, Guid refId, string refCode,
        IEnumerable<SaleIssueLine> lines, CancellationToken ct);

    /// <summary>Cancels the issue for a source document: reversal entries, stock returned.</summary>
    Task CancelByRef(string refType, Guid refId, string reason, CancellationToken ct);
}
