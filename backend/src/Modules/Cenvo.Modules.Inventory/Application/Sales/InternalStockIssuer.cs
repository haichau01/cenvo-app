namespace Cenvo.Modules.Inventory.Application.Sales;

public class InternalStockIssuer(RefIssueService issues, IBranchStockPolicy policy) : IInternalStockIssuer
{
    public async Task<IReadOnlyList<IssuedCost>> IssueForUse(Guid branchId, string refType, Guid refId, string refCode,
        IEnumerable<SaleIssueLine> lines, CancellationToken ct)
    {
        var allowNegative = await policy.AllowNegativeStock(branchId, ct);
        var doc = await issues.Issue(StockDocumentType.InternalIssue, branchId, refType, refId, refCode, lines, allowNegative, ct);
        return doc?.Lines.Select(l => new IssuedCost(l.ProductId, l.UnitPrice)).ToList() ?? [];
    }

    public Task CancelByRef(string refType, Guid refId, string reason, CancellationToken ct) =>
        issues.CancelByRef(refType, refId, reason, ct);
}
