namespace Cenvo.Modules.Inventory.Application.Sales;

public class SaleStockIssuer(RefIssueService issues) : ISaleStockIssuer
{
    // Sales may always drive stock negative (never block a customer); negative stock shows in alerts / stock reports.
    public Task IssueForSale(Guid branchId, string refType, Guid refId, string refCode,
        IEnumerable<SaleIssueLine> lines, CancellationToken ct) =>
        issues.Issue(StockDocumentType.SaleIssue, branchId, refType, refId, refCode, lines, allowNegative: true, ct);

    public Task ReturnFromSale(Guid branchId, string saleRefType, Guid saleRefId, string refType, Guid refId, string refCode,
        IEnumerable<SaleIssueLine> lines, CancellationToken ct) =>
        issues.Return(branchId, saleRefType, saleRefId, refType, refId, refCode, lines, ct);

    public Task CancelByRef(string refType, Guid refId, string reason, CancellationToken ct) =>
        issues.CancelByRef(refType, refId, reason, ct);
}
