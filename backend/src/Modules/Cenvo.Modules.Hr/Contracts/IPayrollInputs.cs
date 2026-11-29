namespace Cenvo.Modules.Hr.Contracts;

/// <summary>An employee's pay terms for one month (the salary rate in force on the 1st; zero before the first rate).</summary>
public record PayProfile
{
    public required Guid EmployeeId { get; init; }
    public required string FullName { get; init; }
    public required Department Department { get; init; }
    public required string Position { get; init; }
    public required bool HasRate { get; init; }
    public required decimal MonthlySalary { get; init; }
    public required decimal Allowance { get; init; }
    public required decimal OvertimeHourlyRate { get; init; }
}

/// <remarks>Built in SQL → init properties.</remarks>
public record PayAdjustmentFact
{
    public required Guid Id { get; init; }
    public required Guid EmployeeId { get; init; }
    public required AdjustmentKind Kind { get; init; }
    public required decimal Amount { get; init; }
    public required DateOnly Date { get; init; }
    public required string Reason { get; init; }
    public required string RecordedByName { get; init; }
}

/// <summary>What payroll needs from HR. Reads every branch the current user can see (payroll runs chain-wide).</summary>
public interface IPayrollInputs
{
    /// <summary>
    /// Everyone employed during the month (hired on or before its last day, not left before its first day),
    /// plus <paramref name="alsoInclude"/> (people with pay to settle, e.g. a commission taken back after they left).
    /// </summary>
    Task<List<PayProfile>> Profiles(DateOnly month, IReadOnlyCollection<Guid> alsoInclude, CancellationToken ct);

    /// <summary>Active (not cancelled) advances, bonuses and penalties dated inside the month.</summary>
    Task<List<PayAdjustmentFact>> Adjustments(DateOnly month, CancellationToken ct);
}
