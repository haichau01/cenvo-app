namespace Cenvo.Modules.Retail.Domain;

/// <summary>A sold unit brought in for warranty (phiếu bảo hành): received → ready → returned to the customer.</summary>
public class WarrantyClaim : BaseEntity, IBranchScoped
{
    public const string CodePrefix = "PB";

    public Guid BranchId { get; set; }
    public string Code { get; set; } = "";
    public Guid InvoiceId { get; set; }
    public string InvoiceCode { get; set; } = "";
    public Guid InvoiceLineId { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string? SerialNo { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerPhone { get; set; }
    public DateTime ReceivedAt { get; set; }
    public DateOnly WarrantyUntil { get; set; }
    /// <summary>Still under warranty on the day it was received (out-of-warranty units can be taken in as paid repairs).</summary>
    public bool InWarranty { get; set; }
    public string Problem { get; set; } = "";
    public WarrantyStatus Status { get; set; } = WarrantyStatus.Received;
    public string? Resolution { get; set; }
    public DateTime? ReadyAt { get; set; }
    public DateTime? ReturnedAt { get; set; }
    public string? CancelReason { get; set; }
    public string ReceivedByName { get; set; } = "";

    public static WarrantyClaim Receive(RetailInvoice invoice, RetailInvoiceLine line, string? serialNo, string code, DateTime now,
        string problem, string receivedByName)
    {
        if (string.IsNullOrWhiteSpace(problem)) throw new BusinessException(RetailErrors.ProblemRequired);
        if (serialNo != null && (!line.Serials.Contains(serialNo) || line.ReturnedSerials.Contains(serialNo))) throw new BusinessException(RetailErrors.SerialNotOnLine);
        var until = WarrantyPeriod.Until(invoice.IssuedAt, line.WarrantyMonths);
        return new WarrantyClaim
        {
            BranchId = invoice.BranchId, Code = code, InvoiceId = invoice.Id, InvoiceCode = invoice.Code, InvoiceLineId = line.Id,
            ProductId = line.ProductId, ProductName = line.ProductName, SerialNo = serialNo, CustomerName = invoice.CustomerName,
            CustomerPhone = invoice.CustomerPhone, ReceivedAt = now, WarrantyUntil = until,
            InWarranty = WarrantyPeriod.Covers(until, DateOnly.FromDateTime(VnTime.ToLocal(now))), Problem = problem.Trim(), ReceivedByName = receivedByName,
        };
    }

    public void MarkReady(string resolution, DateTime now)
    {
        EnsureOpen();
        if (string.IsNullOrWhiteSpace(resolution)) throw new BusinessException(RetailErrors.ResolutionRequired);
        Resolution = resolution.Trim();
        Status = WarrantyStatus.Ready;
        ReadyAt = now;
    }

    public void MarkReturned(DateTime now)
    {
        EnsureOpen();
        if (Status != WarrantyStatus.Ready) throw new BusinessException(RetailErrors.WarrantyNotReady);
        Status = WarrantyStatus.Returned;
        ReturnedAt = now;
    }

    public void Cancel(string reason)
    {
        EnsureOpen();
        if (string.IsNullOrWhiteSpace(reason)) throw new BusinessException(RetailErrors.CancelReasonRequired);
        Status = WarrantyStatus.Cancelled;
        CancelReason = reason.Trim();
    }

    private void EnsureOpen()
    {
        if (Status is WarrantyStatus.Returned or WarrantyStatus.Cancelled) throw new BusinessException(RetailErrors.WarrantyClosed);
    }
}
