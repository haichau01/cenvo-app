namespace Cenvo.Modules.Schedule.Application.Requests;

/// <summary>
/// Leave per planned shift. The branch manager approves it: the person comes off the shift, paid while the year's annual
/// leave covers it, else unpaid.
/// </summary>
public class LeaveService(AppDbContext db, ICurrentUser user, IEmployeeDirectory employees, IHolidayCalendar holidays,
    IPayPeriodLock periods)
{
    public const int MaxShiftsPerRequest = 14;

    public async Task<List<Guid>> Request(LeaveRequestInput input, CancellationToken ct)
    {
        var me = user.Me();
        var ids = input.AssignmentIds.Distinct().Take(MaxShiftsPerRequest).ToList();
        var shifts = await db.OwnedBy<ShiftAssignment>(a => ids.Contains(a.Id) && a.EmployeeId == me).AsNoTracking().ToListAsync(ct);
        if (shifts.Count == 0 || shifts.Count != ids.Count) throw new BusinessException(ScheduleErrors.NotYourShift);
        var offDays = await holidays.Between(shifts.Min(s => s.Date), shifts.Max(s => s.Date), ct);
        var now = DateTime.UtcNow;

        var leadHours = new Dictionary<Guid, int>();
        foreach (var branchId in shifts.Select(s => s.BranchId).Distinct()) // a person works at one or two branches
            leadHours[branchId] = await db.LeadHoursOf(branchId, ct);

        var requests = shifts.OrderBy(s => s.StartsAt)
            .Select(s => LeaveRequest.For(s, input.Reason, offDays.Contains(s.Date), now, leadHours[s.BranchId]))
            .ToList();
        db.AddRange(requests);
        await db.SaveRequest(ScheduleErrors.LeaveOpen, ct); // one open leave per shift
        return requests.Select(r => r.Id).ToList();
    }

    public async Task Withdraw(Guid id, CancellationToken ct)
    {
        var me = user.Me();
        var leave = await db.OwnedBy<LeaveRequest>(l => l.Id == id && l.EmployeeId == me).FirstOrDefaultAsync(ct)
                    ?? throw new NotFoundException("đơn nghỉ", id);
        leave.Withdraw();
        await db.SaveRequest(ScheduleErrors.Concurrency, ct);
    }

    /// <summary>A late decision (shift already over) is still allowed while the month's payroll is open.</summary>
    public async Task Approve(Guid id, CancellationToken ct)
    {
        var leave = await Find(id, ct);
        await periods.EnsureOpen(leave.Date, ct);
        var shift = await db.Set<ShiftAssignment>().FirstOrDefaultAsync(a => a.Id == leave.AssignmentId && a.EmployeeId == leave.EmployeeId, ct)
                    ?? throw new BusinessException(ScheduleErrors.ShiftGone);

        leave.Approve(user.AsReviewer(), await PaidMinutesLeft(leave.EmployeeId, leave.Date.Year, ct), DateTime.UtcNow);
        db.Remove(shift);
        await db.SaveRequest(ScheduleErrors.Concurrency, ct);
    }

    public async Task Reject(Guid id, RejectRequestInput input, CancellationToken ct)
    {
        var leave = await Find(id, ct);
        leave.Reject(user.AsReviewer(), input.Reason, DateTime.UtcNow);
        await db.SaveRequest(ScheduleErrors.Concurrency, ct);
    }

    private async Task<int> PaidMinutesLeft(Guid employeeId, int year, CancellationToken ct)
    {
        var employment = (await employees.Employment([employeeId], ct)).GetValueOrDefault(employeeId);
        var used = (await db.PaidLeaveUsed([employeeId], year, ct)).GetValueOrDefault(employeeId);
        return LeaveAllowance.EntitledMinutes(employment, year) - used;
    }

    private async Task<LeaveRequest> Find(Guid id, CancellationToken ct) =>
        await db.Set<LeaveRequest>().FirstOrDefaultAsync(l => l.Id == id, ct) ?? throw new NotFoundException("đơn nghỉ", id);
}
