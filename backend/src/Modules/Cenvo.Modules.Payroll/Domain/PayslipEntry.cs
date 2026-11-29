namespace Cenvo.Modules.Payroll.Domain;

/// <summary>One advance, bonus, penalty or commission take-back listed on a payslip (snapshot; amount is positive).</summary>
public class PayslipEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PayslipId { get; set; }
    public PayslipEntryKind Kind { get; set; }
    public DateOnly Date { get; set; }
    /// <summary>The reason, or the cancelled wash ticket's code.</summary>
    public string Description { get; set; } = "";
    public string? RecordedByName { get; set; }
    public decimal Amount { get; set; }
}
