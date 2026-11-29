namespace Cenvo.Modules.Retail.Domain;

/// <summary>
/// One receipt (phiếu thu) or payment (phiếu chi) in a branch's cash or bank fund. Entries made by invoices and returns are
/// cancelled through them; never deleted.
/// </summary>
public class CashEntry : BaseEntity, IBranchScoped
{
    public const string ReceiptPrefix = "PT";
    public const string PaymentPrefix = "PC";

    public Guid BranchId { get; set; }
    public string Code { get; set; } = "";
    public DateTime At { get; set; }
    public CashFund Fund { get; set; }
    public CashDirection Direction { get; set; }
    public CashCategory Category { get; set; }
    /// <summary>Always positive; <see cref="Direction"/> gives the sign.</summary>
    public decimal Amount { get; set; }
    public string? PartnerName { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid? SupplierId { get; set; }
    /// <summary>Document that produced the entry (invoice, return) — null for manual entries and collections.</summary>
    public string? RefType { get; set; }
    public Guid? RefId { get; set; }
    public string? RefCode { get; set; }
    public string? Note { get; set; }
    public string CreatedByName { get; set; } = "";
    public DocumentStatus Status { get; set; } = DocumentStatus.Posted;
    public string? CancelReason { get; set; }
    public List<CashAllocation> Allocations { get; set; } = [];

    public decimal Signed => Direction == CashDirection.In ? Amount : -Amount;
    public bool IsFromDocument => RefType != null;

    public static string PrefixFor(CashDirection direction) => direction == CashDirection.In ? ReceiptPrefix : PaymentPrefix;

    public static CashEntry Create(Guid branchId, string code, DateTime at, CashFund fund, CashDirection direction,
        CashCategory category, decimal amount, string? partnerName, string? note, string createdByName)
    {
        if (amount <= 0 || !Money.IsWholeVnd(amount)) throw new BusinessException(RetailErrors.InvalidAmount);
        return new CashEntry
        {
            BranchId = branchId, Code = code, At = at, Fund = fund, Direction = direction, Category = category, Amount = amount,
            PartnerName = string.IsNullOrWhiteSpace(partnerName) ? null : partnerName.Trim(),
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(), CreatedByName = createdByName,
        };
    }

    public CashEntry For(RetailInvoice invoice, string refType, Guid refId, string refCode)
    {
        CustomerId = invoice.CustomerId;
        RefType = refType;
        RefId = refId;
        RefCode = refCode;
        return Allocate(invoice, Amount);
    }

    /// <summary>Applies part of this entry to an invoice (in: paid more, out: refunded).</summary>
    public CashEntry Allocate(RetailInvoice invoice, decimal amount)
    {
        invoice.AddPaid(Direction == CashDirection.In ? amount : -amount);
        Allocations.Add(new CashAllocation { EntryId = Id, InvoiceId = invoice.Id, Amount = amount });
        return this;
    }

    /// <summary>Cancels the entry and takes its money back off the invoices it paid. Invoices must be the allocated ones.</summary>
    public void Cancel(string reason, IReadOnlyDictionary<Guid, RetailInvoice> invoices)
    {
        if (Status == DocumentStatus.Cancelled) throw new BusinessException(RetailErrors.EntryCancelled);
        if (string.IsNullOrWhiteSpace(reason)) throw new BusinessException(RetailErrors.CancelReasonRequired);
        foreach (var allocation in Allocations)
            invoices[allocation.InvoiceId].RemovePaid(Direction == CashDirection.In ? allocation.Amount : -allocation.Amount);
        Status = DocumentStatus.Cancelled;
        CancelReason = reason.Trim();
    }
}
