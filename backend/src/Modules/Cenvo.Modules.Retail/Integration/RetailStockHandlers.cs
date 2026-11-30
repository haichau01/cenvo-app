namespace Cenvo.Modules.Retail.Integration;

/// <summary>Invoice issued → goods (and their serials) leave the branch's default warehouse at moving-average cost.</summary>
public class RetailInvoiceIssuedHandler(ISaleStockIssuer stock) : IDomainEventHandler<RetailInvoiceIssued>
{
    public Task Handle(RetailInvoiceIssued e, CancellationToken ct) =>
        stock.IssueForSale(e.BranchId, RetailInvoice.StockRefType, e.InvoiceId, e.Code, e.Lines.ToSaleLines(), ct);
}

/// <summary>Invoice cancelled → reversal entries, goods and serials back in stock.</summary>
public class RetailInvoiceCancelledHandler(ISaleStockIssuer stock) : IDomainEventHandler<RetailInvoiceCancelled>
{
    public Task Handle(RetailInvoiceCancelled e, CancellationToken ct) =>
        stock.CancelByRef(RetailInvoice.StockRefType, e.InvoiceId, $"Hủy hóa đơn {e.Code}: {e.Reason}", ct);
}

/// <summary>Goods returned → back into stock at the cost they left with on the invoice.</summary>
public class SalesReturnPostedHandler(ISaleStockIssuer stock) : IDomainEventHandler<SalesReturnPosted>
{
    public Task Handle(SalesReturnPosted e, CancellationToken ct) =>
        stock.ReturnFromSale(e.BranchId, RetailInvoice.StockRefType, e.InvoiceId, SalesReturn.StockRefType, e.ReturnId, e.Code,
            e.Lines.ToSaleLines(), ct);
}

public class SalesReturnCancelledHandler(ISaleStockIssuer stock) : IDomainEventHandler<SalesReturnCancelled>
{
    public Task Handle(SalesReturnCancelled e, CancellationToken ct) =>
        stock.CancelByRef(SalesReturn.StockRefType, e.ReturnId, $"Hủy phiếu trả {e.Code}: {e.Reason}", ct);
}

internal static class RetailStockLines
{
    public static IEnumerable<SaleIssueLine> ToSaleLines(this IEnumerable<RetailStockLine> lines) =>
        lines.Select(l => new SaleIssueLine(l.ProductId, l.Quantity, l.Serials));
}
