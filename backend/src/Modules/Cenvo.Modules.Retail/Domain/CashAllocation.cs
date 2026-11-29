namespace Cenvo.Modules.Retail.Domain;

/// <summary>How much of a cash entry went to (or came back from) one invoice.</summary>
public class CashAllocation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EntryId { get; set; }
    public Guid InvoiceId { get; set; }
    public decimal Amount { get; set; }
}
