namespace Cenvo.Modules.Payroll.Application.Payrolls;

public record DraftSlip(Payslip Slip, string[] Warnings);

/// <summary>
/// Works out a month's payslips live from HR (pay terms, adjustments), attendance (timesheets) and car wash (commission).
/// Reads every branch the current user can see — the payroll endpoints run chain-wide.
/// </summary>
public class PayrollDraftService(AppDbContext db, IPayrollInputs hr, IMonthTimesheets timesheets, IWashCommissions commissions,
    IUserAccounts accounts)
{
    public async Task<List<DraftSlip>> Build(DateOnly month, DateTime now, CancellationToken ct)
    {
        var (first, last) = PayPeriod.Of(month);
        var sheets = await timesheets.Month(first, ct);
        var earned = (await commissions.Earned(VnTime.StartOfDayUtc(first), VnTime.StartOfDayUtc(first.AddMonths(1)), ct))
            .ToDictionary(c => c.UserId);
        var entries = (await AdjustmentEntries(first, ct)).Concat(await ReversalEntries(first, now, ct))
            .ToLookup(e => e.EmployeeId, e => e.Entry);

        var active = sheets.Keys.Concat(earned.Keys).Concat(entries.Select(g => g.Key)).ToHashSet();
        var profiles = (await hr.Profiles(first, active, ct)).ToDictionary(p => p.EmployeeId);
        var noProfile = active.Where(id => !profiles.ContainsKey(id)).ToList();
        var names = noProfile.Count == 0 ? [] : (await accounts.List(noProfile, ct)).ToDictionary(u => u.Id, u => u.FullName);

        return profiles.Keys.Concat(noProfile)
            .Select(id => Draft(id, profiles.GetValueOrDefault(id), names.GetValueOrDefault(id, ""), sheets.GetValueOrDefault(id),
                earned.GetValueOrDefault(id), entries[id].ToList(), last.Day))
            .Where(d => !d.Slip.IsEmpty)
            .OrderBy(d => d.Slip.EmployeeName)
            .ToList();
    }

    private static DraftSlip Draft(Guid id, PayProfile? profile, string accountName, TimesheetTotals? sheet, EarnedCommission? earned,
        List<PayslipEntry> entries, int daysInMonth)
    {
        var slip = Payslip.Create(new PayslipSource
        {
            EmployeeId = id,
            EmployeeName = profile?.FullName ?? accountName,
            Department = profile?.Department,
            Position = profile?.Position,
            DaysInMonth = daysInMonth,
            MonthlySalary = profile?.MonthlySalary ?? 0,
            Allowance = profile?.Allowance ?? 0,
            OvertimeHourlyRate = profile?.OvertimeHourlyRate ?? 0,
            Timesheet = sheet,
            CommissionTickets = earned?.TicketCount ?? 0,
            Commission = earned?.Amount ?? 0,
            Entries = entries,
        });
        return new DraftSlip(slip, DraftWarnings.For(profile != null, profile?.HasRate ?? false, sheet, slip));
    }

    private async Task<IEnumerable<(Guid EmployeeId, PayslipEntry Entry)>> AdjustmentEntries(DateOnly first, CancellationToken ct) =>
        (await hr.Adjustments(first, ct)).Select(a => (a.EmployeeId, new PayslipEntry
        {
            Kind = (PayslipEntryKind)a.Kind, // same numbers (see PayslipEntryKind)
            Date = a.Date,
            Description = a.Reason,
            RecordedByName = a.RecordedByName,
            Amount = a.Amount,
        }));

    /// <summary>
    /// Commission already paid in a locked month whose ticket was cancelled after that lock: taken back in the next payroll.
    /// The window starts when the previous month was locked (months are locked in order), so each one is taken back once.
    /// </summary>
    private async Task<IEnumerable<(Guid EmployeeId, PayslipEntry Entry)>> ReversalEntries(DateOnly first, DateTime now,
        CancellationToken ct)
    {
        var locked = db.Set<MonthlyPayroll>().AsNoTracking().Where(p => p.Status == PayrollStatus.Locked);
        var previousLockedAt = await locked.Where(p => p.Month == first.AddMonths(-1)).Select(p => (DateTime?)p.LockedAt)
            .FirstOrDefaultAsync(ct);
        if (previousLockedAt == null) return [];
        var earliest = await locked.MinAsync(p => p.Month, ct);

        var cancelled = await commissions.Cancelled(VnTime.StartOfDayUtc(earliest), VnTime.StartOfDayUtc(first),
            previousLockedAt.Value, now, ct);
        return cancelled.Select(c => (c.UserId, new PayslipEntry
        {
            Kind = PayslipEntryKind.CommissionReversal,
            Date = DateOnly.FromDateTime(VnTime.ToLocal(c.CancelledAt)),
            Description = $"Phiếu {c.TicketCode} bị hủy sau khi đã tính lương",
            Amount = c.Amount,
        }));
    }
}
