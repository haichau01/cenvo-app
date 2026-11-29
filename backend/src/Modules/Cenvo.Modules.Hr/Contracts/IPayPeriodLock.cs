namespace Cenvo.Modules.Hr.Contracts;

/// <summary>
/// Pay periods (calendar months) whose payroll is locked. Anything that changes pay for a day of a locked month
/// (adjustments, punches, holidays, salary rates) is refused. Declared here, implemented by the Payroll module.
/// </summary>
public interface IPayPeriodLock
{
    /// <summary>Throws a <see cref="BusinessException"/> when the month of <paramref name="day"/> is locked.</summary>
    Task EnsureOpen(DateOnly day, CancellationToken ct);
}
