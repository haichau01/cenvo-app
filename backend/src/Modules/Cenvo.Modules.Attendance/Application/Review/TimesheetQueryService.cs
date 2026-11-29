using Cenvo.Modules.Attendance.Application.Holidays;

namespace Cenvo.Modules.Attendance.Application.Review;

/// <summary>Monthly timesheets: the branch's (managers), the chain's (payroll) and one's own across branches (everyone).</summary>
public class TimesheetQueryService(AppDbContext db, ICurrentUser user, IShiftRoster roster, IBranchDirectory branches,
    IEmployeeDirectory employees) : IMonthTimesheets
{
    /// <summary>A month of a busy branch fits well under this.</summary>
    public const int MaxRows = 5000;
    /// <summary>A month of the whole chain (payroll).</summary>
    public const int MaxChainRows = 50000;

    public async Task<TimesheetDto> Branch(DateOnly month, CancellationToken ct)
    {
        var (first, last) = PayPeriod.Of(month);
        var holidays = await db.Between(first, last, ct);
        var people = await People(first, last, holidays.Multipliers(), MaxRows, ct);
        var rows = people
            .Select(p => new TimesheetRowDto(p.Key, p.Value.Name, p.Value.Totals))
            .OrderBy(r => r.EmployeeName)
            .ToList();
        return new TimesheetDto(first, last.Day, holidays, rows);
    }

    public async Task<Dictionary<Guid, TimesheetTotals>> Month(DateOnly month, CancellationToken ct)
    {
        var (first, last) = PayPeriod.Of(month);
        var holidays = await db.Between(first, last, ct);
        var people = await People(first, last, holidays.Multipliers(), MaxChainRows, ct);
        return people.ToDictionary(p => p.Key, p => p.Value.Totals);
    }

    /// <summary>
    /// The signed-in person's own month in every branch.
    /// IgnoreQueryFilters: single table, filtered by the person — only their own punches.
    /// </summary>
    public async Task<MyAttendanceDto> Mine(DateOnly month, CancellationToken ct)
    {
        var (first, last) = PayPeriod.Of(month);
        var me = user.UserId ?? throw new InvalidOperationException("Signed-in user without an id.");
        var now = DateTime.UtcNow;
        var holidays = await db.Between(first, last, ct);
        var records = await db.Set<AttendanceRecord>().IgnoreQueryFilters().AsNoTracking()
            .Where(r => r.EmployeeId == me && r.WorkDate >= first && r.WorkDate <= last)
            .OrderBy(r => r.CheckInAt)
            .Take(Limits.MaxListSize)
            .ToListAsync(ct);
        var shifts = await roster.OfEmployee(me, first, last, ct);
        var leaves = await roster.LeavesOfEmployee(me, first, last, ct);

        var branchNames = new Dictionary<Guid, string>();
        foreach (var branchId in records.Select(r => r.BranchId).Distinct()) // a person works at one or two branches
            branchNames[branchId] = (await branches.Contact(branchId, ct))?.Name ?? "";
        var rows = records.Select(r => AttendanceRowDto.From(r, editCount: 0, now) with { BranchName = branchNames[r.BranchId] }).ToList();
        var employment = (await employees.Employment([me], ct)).GetValueOrDefault(me);
        return new MyAttendanceDto(first, last.Day, holidays, Totals(records, shifts, leaves, holidays.Multipliers(), employment, now), rows);
    }

    /// <summary>Totals per person with punches or planned shifts in the branches the current user can see.</summary>
    private async Task<Dictionary<Guid, (string Name, TimesheetTotals Totals)>> People(DateOnly first, DateOnly last,
        IReadOnlyDictionary<DateOnly, decimal> holidays, int maxRows, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var records = await db.Set<AttendanceRecord>().AsNoTracking()
            .Where(r => r.WorkDate >= first && r.WorkDate <= last)
            .OrderBy(r => r.CheckInAt)
            .Take(maxRows)
            .ToListAsync(ct);
        var shifts = await roster.Between(first, last, employeeId: null, ct);
        var leaves = await roster.Leaves(first, last, ct);

        var names = shifts.GroupBy(s => s.EmployeeId).ToDictionary(g => g.Key, g => g.Last().EmployeeName);
        foreach (var l in leaves) names.TryAdd(l.EmployeeId, l.EmployeeName); // on leave all month still gets paid
        foreach (var r in records) names[r.EmployeeId] = r.EmployeeName; // the latest spelling wins
        var punchesOf = records.ToLookup(r => r.EmployeeId);
        var shiftsOf = shifts.ToLookup(s => s.EmployeeId);
        var leavesOf = leaves.ToLookup(l => l.EmployeeId);
        var employment = await employees.Employment(names.Keys.ToList(), ct);
        return names.ToDictionary(n => n.Key,
            n => (n.Value, Totals(punchesOf[n.Key], shiftsOf[n.Key], leavesOf[n.Key], holidays, employment.GetValueOrDefault(n.Key), now)));
    }

    private static TimesheetTotals Totals(IEnumerable<AttendanceRecord> records, IEnumerable<RosterShift> shifts,
        IEnumerable<RosterLeave> leaves, IReadOnlyDictionary<DateOnly, decimal> holidays, EmploymentPeriod? employment, DateTime now) =>
        Timesheet.Calculate(
            records.Select(r => PunchFact.From(r, now)).ToList(),
            shifts.Select(s => new PlannedFact(s.AssignmentId, s.EndsAt <= now)).ToList(),
            holidays, employment, leaves.ToList());
}
