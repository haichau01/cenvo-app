namespace Cenvo.Modules.Payroll.Application.Payrolls;

/// <summary>HR and attendance ask this before changing anything dated in a month.</summary>
public class PayPeriodLockPolicy(AppDbContext db) : IPayPeriodLock
{
    public async Task EnsureOpen(DateOnly day, CancellationToken ct)
    {
        var month = PayPeriod.FirstDay(day);
        if (await db.Set<MonthlyPayroll>().Locked().AnyAsync(p => p.Month == month, ct))
            throw new BusinessException(PayrollErrors.MonthLocked(month));
    }
}
