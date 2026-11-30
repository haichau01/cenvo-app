namespace Cenvo.Modules.Retail.Domain;

/// <summary>
/// Appliance sale (retail or wholesale — the customer's group decides the prices). Money owed:
/// <c>Due = Total − Returned − Paid</c>. Paid is the sum of cash entries allocated to this invoice.
/// </summary>
public class RetailInvoice : BaseEntity, IBranchScoped
{
    public const string CodePrefix = "BH";
    public const string StockRefType = "RetailInvoice";

    public Guid BranchId { get; set; }
    public string Code { get; set; } = "";
    public DateTime IssuedAt { get; set; }
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Issued;
    public Guid? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerPhone { get; set; }
    public Guid? GroupId { get; set; }
    public string? GroupName { get; set; }
    public Guid SellerId { get; set; }
    public string SellerName { get; set; } = "";
    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Total { get; set; }
    /// <summary>Value of goods returned (net of their discount share).</summary>
    public decimal Returned { get; set; }
    public decimal Paid { get; set; }
    public string? Note { get; set; }
    public Guid? ApprovedBy { get; set; }
    public string? ApprovedByName { get; set; }
    public string? CancelReason { get; set; }
    public DateTime? CancelledAt { get; set; }
    [System.ComponentModel.DataAnnotations.Timestamp] public uint Version { get; set; }
    public List<RetailInvoiceLine> Lines { get; set; } = [];

    public decimal Due => Total - Returned - Paid;

    public static RetailInvoice Create(Guid branchId, string code, DateTime now, RetailCustomer? customer, string? groupName,
        Guid sellerId, string sellerName, string? note) => new()
    {
        BranchId = branchId, Code = code, IssuedAt = now, CustomerId = customer?.Id, CustomerName = customer?.Name,
        CustomerPhone = customer?.Phone, GroupId = customer?.GroupId, GroupName = groupName, SellerId = sellerId,
        SellerName = sellerName, Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
    };

    /// <summary>Totals the lines, checks the discount and who approved price changes, then raises the stock event.</summary>
    public void Issue(IReadOnlyCollection<RetailInvoiceLine> lines, decimal discount, ManagerApproval? approval)
    {
        if (lines.Count == 0) throw new BusinessException(RetailErrors.NoLines);
        foreach (var line in lines) line.InvoiceId = Id;
        Lines.AddRange(lines);
        Subtotal = lines.Sum(l => l.Amount);
        if (discount < 0 || discount > Subtotal || !Money.IsWholeVnd(discount)) throw new BusinessException(RetailErrors.InvalidDiscount);
        Discount = discount;
        Total = Subtotal - discount;

        var needsApproval = lines.Any(l => l.PriceChanged) || Money.DiscountNeedsApproval(Subtotal, discount);
        if (needsApproval && approval == null) throw new BusinessException(RetailErrors.ApprovalRequired);
        if (needsApproval) (ApprovedBy, ApprovedByName) = (approval!.UserId, approval.FullName);

        Raise(new RetailInvoiceIssued(Id, BranchId, Code,
            lines.Select(l => new RetailStockLine(l.ProductId, l.Quantity, l.Serials)).ToList()));
    }

    /// <summary>Money received for this invoice (negative = refunded).</summary>
    public void AddPaid(decimal amount)
    {
        EnsureIssued();
        if (Paid + amount < 0 || amount > Due) throw new BusinessException(RetailErrors.OverPaid);
        Paid += amount;
    }

    /// <summary>A cancelled cash entry takes its money back off the invoice (no checks: the entry was valid when posted).</summary>
    public void RemovePaid(decimal amount) => Paid -= amount;

    /// <summary>Records returned goods; returns the money to refund (what the customer paid above the new total).</summary>
    public decimal RegisterReturn(decimal value)
    {
        EnsureIssued();
        Returned += value;
        return Math.Max(0, Paid - (Total - Returned));
    }

    public void UndoReturn(decimal value) => Returned -= value;

    public void Cancel(string reason, DateTime now)
    {
        EnsureIssued();
        if (string.IsNullOrWhiteSpace(reason)) throw new BusinessException(RetailErrors.CancelReasonRequired);
        if (Lines.Any(l => l.ReturnedQuantity > 0)) throw new BusinessException(RetailErrors.InvoiceHasReturns);
        Status = InvoiceStatus.Cancelled;
        CancelReason = reason.Trim();
        CancelledAt = now;
        Raise(new RetailInvoiceCancelled(Id, Code, CancelReason));
    }

    public void EnsureIssued()
    {
        if (Status == InvoiceStatus.Cancelled) throw new BusinessException(RetailErrors.InvoiceCancelled);
    }

    /// <summary>True when every unit has been returned — the last return takes whatever value is left (no rounding drift).</summary>
    public bool FullyReturned => Lines.All(l => l.RemainingQuantity == 0);
}
