namespace Cenvo.Modules.Payroll.Application.Payrolls;

/// <summary>The owner (Admin) locks a month's payroll, cancels a mistaken lock, and records who has been paid.</summary>
public class PayrollService(AppDbContext db, ICurrentUser user, PayrollDraftService drafts)
{
    public async Task<Guid> Lock(LockInput input, CancellationToken ct)
    {
        var latest = await db.LatestLockedMonth(ct);
        var today = VnTime.Today;
        MonthlyPayroll.EnsureCanLock(input.Month, latest, today); // before the heavy work
        var now = DateTime.UtcNow;
        var slips = (await drafts.Build(input.Month, now, ct)).Select(d => d.Slip).ToList();

        var payroll = MonthlyPayroll.Lock(input.Month, latest, slips, user.FullName, now, today);
        db.Add(payroll);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex is not DbUpdateConcurrencyException)
        {
            throw new BusinessException(PayrollErrors.AlreadyLocked); // unique locked month: another device locked it first
        }
        return payroll.Id;
    }

    public async Task Cancel(Guid id, CancelPayrollInput input, CancellationToken ct)
    {
        var payroll = await db.Set<MonthlyPayroll>().FirstOrDefaultAsync(p => p.Id == id, ct) ?? throw new NotFoundException("bảng lương", id);
        var isLatest = await db.LatestLockedMonth(ct) == payroll.Month;
        payroll.Cancel(input.Reason, isLatest, user.FullName, DateTime.UtcNow);
        await Save(ct);
    }

    public async Task Pay(Guid id, Guid payslipId, CancellationToken ct)
    {
        var payroll = await WithPayslips(id, ct);
        payroll.Pay(payslipId, user.FullName, DateTime.UtcNow);
        await Save(ct);
    }

    public async Task<int> PayAll(Guid id, CancellationToken ct)
    {
        var payroll = await WithPayslips(id, ct);
        var count = payroll.PayAll(user.FullName, DateTime.UtcNow);
        await Save(ct);
        return count;
    }

    private async Task<MonthlyPayroll> WithPayslips(Guid id, CancellationToken ct) =>
        await db.Set<MonthlyPayroll>().Include(p => p.Payslips).FirstOrDefaultAsync(p => p.Id == id, ct)
        ?? throw new NotFoundException("bảng lương", id);

    private async Task Save(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessException(PayrollErrors.Concurrency);
        }
    }
}
