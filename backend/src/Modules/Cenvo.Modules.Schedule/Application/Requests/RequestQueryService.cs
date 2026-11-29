namespace Cenvo.Modules.Schedule.Application.Requests;

/// <summary>Requests as staff see them (their own, every branch) and as the branch manager sees them (to decide).</summary>
public class RequestQueryService(AppDbContext db, ICurrentUser user, IStaffDirectory staff, IEmployeeDirectory employees)
{
    /// <summary>Decided requests stay on the person's list this long after the shift.</summary>
    public const int HistoryDays = 30;
    public const int ColleagueDaysAhead = 14;

    public async Task<MyRequestsDto> Mine(CancellationToken ct)
    {
        var me = user.Me();
        var since = DateTime.UtcNow.AddDays(-HistoryDays);
        var today = VnTime.Today;
        var claims = await db.OwnedBy<ShiftClaim>(c => c.EmployeeId == me && c.StartsAt >= since).AsNoTracking()
            .OrderByDescending(c => c.StartsAt).Take(Limits.MaxListSize).Select(RequestQueries.ToClaimDto).ToListAsync(ct);
        var swaps = await db.OwnedBy<ShiftSwap>(s => (s.FromEmployeeId == me || s.ToEmployeeId == me) && s.StartsAt >= since).AsNoTracking()
            .OrderByDescending(s => s.StartsAt).Take(Limits.MaxListSize).Select(RequestQueries.ToSwapDto).ToListAsync(ct);
        var leaves = await db.OwnedBy<LeaveRequest>(l => l.EmployeeId == me && l.StartsAt >= since).AsNoTracking()
            .OrderByDescending(l => l.StartsAt).Take(Limits.MaxListSize).Select(RequestQueries.ToLeaveDto).ToListAsync(ct);
        var availability = await db.Set<Availability>().AsNoTracking()
            .Where(a => a.EmployeeId == me && a.Date >= today)
            .OrderBy(a => a.Date)
            .Select(a => new AvailabilityDto { EmployeeId = a.EmployeeId, Date = a.Date, FromTime = a.FromTime, ToTime = a.ToTime, Note = a.Note })
            .ToListAsync(ct);

        return new MyRequestsDto(claims, swaps.Where(s => s.FromEmployeeId == me).ToList(), swaps.Where(s => s.ToEmployeeId == me).ToList(),
            leaves, await Balance(me, today.Year, ct), availability);
    }

    /// <summary>What the branch manager has to decide, oldest shift first.</summary>
    public async Task<PendingRequestsDto> Pending(CancellationToken ct)
    {
        var claims = await db.Set<ShiftClaim>().AsNoTracking().Where(c => c.Status == RequestStatus.Pending)
            .OrderBy(c => c.StartsAt).Take(Limits.MaxListSize).Select(RequestQueries.ToClaimDto).ToListAsync(ct);
        var swaps = await db.Set<ShiftSwap>().AsNoTracking().Where(s => s.Status == SwapStatus.AwaitingManager)
            .OrderBy(s => s.StartsAt).Take(Limits.MaxListSize).Select(RequestQueries.ToSwapDto).ToListAsync(ct);
        var leaves = await db.Set<LeaveRequest>().AsNoTracking().Where(l => l.Status == RequestStatus.Pending)
            .OrderBy(l => l.StartsAt).Take(Limits.MaxListSize).Select(RequestQueries.ToLeaveDto).ToListAsync(ct);

        var year = VnTime.Today.Year;
        var people = leaves.Select(l => l.EmployeeId).Distinct().ToList();
        var employment = await employees.Employment(people, ct);
        var used = await db.PaidLeaveUsed(people, year, ct);
        var withBalance = leaves.Select(l => l with
        {
            PaidMinutesLeft = Math.Max(0, LeaveAllowance.EntitledMinutes(employment.GetValueOrDefault(l.EmployeeId), year)
                                          - used.GetValueOrDefault(l.EmployeeId)),
        }).ToList();
        return new PendingRequestsDto(claims, swaps, withBalance);
    }

    /// <summary>When the branch's staff said they are free, for planning.</summary>
    public async Task<List<AvailabilityDto>> BranchAvailability(DateOnly from, DateOnly to, CancellationToken ct)
    {
        if (to < from || to.DayNumber - from.DayNumber > Availability.MaxDaysAhead) throw new BusinessException(ScheduleErrors.InvalidRange);
        var branchId = user.BranchId ?? throw new BusinessException(ScheduleErrors.NoBranch);
        var people = (await staff.InBranch(branchId, role: null, ct)).ToDictionary(s => s.UserId, s => s.FullName);
        var ids = people.Keys.ToList();
        var rows = await db.Set<Availability>().AsNoTracking()
            .Where(a => ids.Contains(a.EmployeeId) && a.Date >= from && a.Date <= to)
            .OrderBy(a => a.Date).ThenBy(a => a.FromTime)
            .Take(Limits.MaxListSize)
            .Select(a => new AvailabilityDto { EmployeeId = a.EmployeeId, Date = a.Date, FromTime = a.FromTime, ToTime = a.ToTime, Note = a.Note })
            .ToListAsync(ct);
        return rows.Select(r => r with { EmployeeName = people[r.EmployeeId] }).ToList();
    }

    /// <summary>Colleagues in the shift's branch to swap with, and their coming shifts there (to exchange for).</summary>
    public async Task<List<ColleagueDto>> SwapCandidates(Guid assignmentId, CancellationToken ct)
    {
        var me = user.Me();
        var mine = await db.OwnedBy<ShiftAssignment>(a => a.Id == assignmentId && a.EmployeeId == me).AsNoTracking()
                       .FirstOrDefaultAsync(ct) ?? throw new BusinessException(ScheduleErrors.NotYourShift);
        var colleagues = (await staff.InBranch(mine.BranchId, role: null, ct)).Where(s => s.UserId != me).ToList();
        var ids = colleagues.Select(c => c.UserId).ToList();
        var now = DateTime.UtcNow;
        var until = VnTime.Today.AddDays(ColleagueDaysAhead);
        // IgnoreQueryFilters (OwnedBy): only the colleagues of that branch, only their shifts in that same branch.
        var shifts = await db.OwnedBy<ShiftAssignment>(a => ids.Contains(a.EmployeeId) && a.BranchId == mine.BranchId
                                                            && a.StartsAt > now && a.Date <= until).AsNoTracking()
            .OrderBy(a => a.StartsAt)
            .Take(Limits.MaxListSize)
            .Select(a => new { a.EmployeeId, Shift = new ColleagueShiftDto(a.Id, a.Date, a.ShiftName, a.StartTime, a.EndTime) })
            .ToListAsync(ct);
        var shiftsOf = shifts.ToLookup(s => s.EmployeeId, s => s.Shift);
        return colleagues.Select(c => new ColleagueDto(c.UserId, c.FullName, shiftsOf[c.UserId].ToList())).ToList();
    }

    private async Task<LeaveBalanceDto> Balance(Guid employeeId, int year, CancellationToken ct)
    {
        var employment = (await employees.Employment([employeeId], ct)).GetValueOrDefault(employeeId);
        var used = (await db.PaidLeaveUsed([employeeId], year, ct)).GetValueOrDefault(employeeId);
        var pending = await db.OwnedBy<LeaveRequest>(l => l.EmployeeId == employeeId && l.Status == RequestStatus.Pending
                                                          && l.Date.Year == year).SumAsync(l => l.Minutes, ct);
        return new LeaveBalanceDto(year, LeaveAllowance.EntitledMinutes(employment, year), used, pending);
    }
}
