namespace Cenvo.Modules.Payroll.Application.Payrolls;

/// <summary>Payroll screens: a month (locked snapshot or live draft), the year's list (Admin), and one's own payslips.</summary>
public class PayrollQueryService(AppDbContext db, ICurrentUser user, PayrollDraftService drafts)
{
    public async Task<PayrollMonthDto> Month(DateOnly month, CancellationToken ct)
    {
        var (first, last) = PayPeriod.Of(month);
        var latest = await db.LatestLockedMonth(ct);
        var locked = await db.Set<MonthlyPayroll>().AsNoTracking().Locked()
            .Include(p => p.Payslips).ThenInclude(s => s.Entries).AsSplitQuery()
            .FirstOrDefaultAsync(p => p.Month == first, ct);
        if (locked != null)
            return new PayrollMonthDto(first, last.Day, IsLocked: true, locked.Id, locked.LockedAt, locked.LockedByName,
                LockBlockedReason: PayrollErrors.AlreadyLocked, CanCancel: latest == first && locked.PaidCount == 0,
                locked.TotalNet, locked.PaidCount,
                locked.Payslips.OrderBy(s => s.EmployeeName).Select(s => PayslipDto.From(s, stored: true, [])).ToList());

        var slips = await drafts.Build(first, DateTime.UtcNow, ct);
        return new PayrollMonthDto(first, last.Day, IsLocked: false, PayrollId: null, LockedAt: null, LockedByName: null,
            LockBlockedReason: MonthlyPayroll.LockBlocker(first, latest, VnTime.Today), CanCancel: false,
            TotalNet: slips.Sum(d => d.Slip.NetPay), PaidCount: 0,
            slips.Select(d => PayslipDto.From(d.Slip, stored: false, d.Warnings)).ToList());
    }

    /// <summary>Locked and cancelled payrolls of a year, newest first.</summary>
    public Task<List<PayrollSummaryDto>> Year(int year, CancellationToken ct)
    {
        var (first, last) = PayYear.Months(year);
        return db.Set<MonthlyPayroll>().AsNoTracking()
            .Where(p => p.Month >= first && p.Month <= last)
            .OrderByDescending(p => p.Month).ThenByDescending(p => p.LockedAt)
            .Take(Limits.MaxListSize)
            .Select(p => new PayrollSummaryDto
            {
                Id = p.Id,
                Month = p.Month,
                Status = p.Status,
                LockedAt = p.LockedAt,
                LockedByName = p.LockedByName,
                TotalNet = p.TotalNet,
                PayslipCount = p.Payslips.Count,
                PaidCount = p.PaidCount,
                CancelReason = p.CancelReason,
            })
            .ToListAsync(ct);
    }

    /// <summary>The signed-in person's payslips of locked payrolls in a year, newest first.</summary>
    public async Task<List<MyPayslipDto>> Mine(int year, CancellationToken ct)
    {
        var me = user.UserId ?? throw new InvalidOperationException("Signed-in user without an id.");
        var (first, last) = PayYear.Months(year);
        var payrolls = await db.Set<MonthlyPayroll>().AsNoTracking().Locked()
            .Where(p => p.Month >= first && p.Month <= last)
            .Select(p => new { p.Id, p.Month, p.LockedAt })
            .ToDictionaryAsync(p => p.Id, ct);
        var ids = payrolls.Keys.ToList();
        var slips = await db.Set<Payslip>().AsNoTracking().Include(s => s.Entries)
            .Where(s => s.EmployeeId == me && ids.Contains(s.PayrollId))
            .ToListAsync(ct);
        return slips
            .Select(s => new MyPayslipDto(payrolls[s.PayrollId].Month, payrolls[s.PayrollId].LockedAt, PayslipDto.From(s, stored: true, [])))
            .OrderByDescending(p => p.Month)
            .ToList();
    }
}
