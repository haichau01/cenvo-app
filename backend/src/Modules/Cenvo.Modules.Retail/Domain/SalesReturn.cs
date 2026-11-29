namespace Cenvo.Modules.Retail.Domain;

/// <summary>Goods a customer brings back from one invoice (phiếu trả hàng). Exchanges = a return plus a new invoice.</summary>
public class SalesReturn : BaseEntity, IBranchScoped
{
    public const string CodePrefix = "TH";
    public const string StockRefType = "SalesReturn";

    public Guid BranchId { get; set; }
    public string Code { get; set; } = "";
    public DateTime At { get; set; }
    public Guid InvoiceId { get; set; }
    public string InvoiceCode { get; set; } = "";
    public string Reason { get; set; } = "";
    /// <summary>Value of the returned goods (taken off what the customer owes).</summary>
    public decimal Total { get; set; }
    /// <summary>Money given back (the part already paid above the new invoice total).</summary>
    public decimal Refund { get; set; }
    public string CreatedByName { get; set; } = "";
    public DocumentStatus Status { get; set; } = DocumentStatus.Posted;
    public string? CancelReason { get; set; }
    public List<SalesReturnLine> Lines { get; set; } = [];

    /// <param name="lines">Invoice line + quantity + normalized serials.</param>
    public static SalesReturn Create(RetailInvoice invoice, string code, DateTime now, string reason, string createdByName,
        IReadOnlyList<(Guid LineId, decimal Quantity, IReadOnlyList<string> Serials)> lines)
    {
        invoice.EnsureIssued();
        if (string.IsNullOrWhiteSpace(reason)) throw new BusinessException(RetailErrors.ReturnReasonRequired);
        if (lines.Count == 0) throw new BusinessException(RetailErrors.NoLines);
        var ret = new SalesReturn
        {
            BranchId = invoice.BranchId, Code = code, At = now, InvoiceId = invoice.Id, InvoiceCode = invoice.Code,
            Reason = reason.Trim(), CreatedByName = createdByName,
        };
        foreach (var (lineId, quantity, serials) in lines)
        {
            var line = invoice.Lines.FirstOrDefault(l => l.Id == lineId) ?? throw new BusinessException(RetailErrors.ReturnLineNotFound);
            line.Return(quantity, serials);
            ret.Lines.Add(new SalesReturnLine
            {
                ReturnId = ret.Id, InvoiceLineId = line.Id, ProductId = line.ProductId, ProductName = line.ProductName,
                Quantity = quantity, Serials = serials.ToList(),
                Amount = Money.ReturnValue(line.UnitPrice, quantity, invoice.Subtotal, invoice.Discount),
            });
        }
        // The last return of an invoice takes whatever value is left, so rounding never leaves 1đ owed or overpaid.
        ret.Total = invoice.FullyReturned ? invoice.Total - invoice.Returned : ret.Lines.Sum(l => l.Amount);
        ret.Refund = invoice.RegisterReturn(ret.Total);
        ret.Raise(new SalesReturnPosted(ret.Id, ret.BranchId, code, invoice.Id,
            ret.Lines.Select(l => new RetailStockLine(l.ProductId, l.Quantity, l.Serials)).ToList()));
        return ret;
    }

    /// <summary>Puts the goods back on the invoice. The refund entry (if any) is cancelled by the caller.</summary>
    public void Cancel(RetailInvoice invoice, string reason)
    {
        if (Status == DocumentStatus.Cancelled) throw new BusinessException(RetailErrors.ReturnCancelled);
        if (string.IsNullOrWhiteSpace(reason)) throw new BusinessException(RetailErrors.CancelReasonRequired);
        foreach (var line in Lines)
            invoice.Lines.First(l => l.Id == line.InvoiceLineId).UndoReturn(line.Quantity, line.Serials);
        invoice.UndoReturn(Total);
        Status = DocumentStatus.Cancelled;
        CancelReason = reason.Trim();
        Raise(new SalesReturnCancelled(Id, Code, CancelReason));
    }
}

public class SalesReturnLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ReturnId { get; set; }
    public Guid InvoiceLineId { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = "";
    [Precision(18, 3)] public decimal Quantity { get; set; }
    public decimal Amount { get; set; }
    public List<string> Serials { get; set; } = [];
}
