using Cenvo.Modules.Schedule.Application.Templates;

namespace Cenvo.Modules.Schedule.Application.Requests;

/// <summary>Shifts of the current branch in the next two weeks that are short of people of the signed-in person's department.</summary>
public class OpenShiftQueryService(AppDbContext db, ICurrentUser user, IEmployeeDirectory employees, TemplateService templates)
{
    public const int DaysAhead = 14;

    public async Task<List<OpenShiftDto>> Mine(CancellationToken ct)
    {
        _ = user.BranchId ?? throw new BusinessException(ScheduleErrors.NoBranch);
        var me = user.Me();
        var today = VnTime.Today;
        var last = today.AddDays(DaysAhead - 1);
        var shifts = (await templates.List(ct)).Where(t => t.IsActive && t.Needs.Count > 0).ToList();
        var onShift = await db.Set<ShiftAssignment>().AsNoTracking()
            .Where(a => a.Date >= today && a.Date <= last)
            .Select(a => new { a.Date, a.ShiftTemplateId, a.EmployeeId })
            .ToListAsync(ct);
        var departments = await employees.Departments(onShift.Select(a => a.EmployeeId).Append(me).Distinct().ToList(), ct);
        var myDepartment = departments.TryGetValue(me, out var d) ? d : Department.General;
        var claimed = (await db.Set<ShiftClaim>().AsNoTracking()
                .Where(c => c.EmployeeId == me && c.Status == RequestStatus.Pending && c.Date >= today)
                .Select(c => new { c.Date, c.ShiftTemplateId })
                .ToListAsync(ct))
            .Select(c => (c.Date, c.ShiftTemplateId)).ToHashSet();
        var now = DateTime.UtcNow;

        return (from day in Enumerable.Range(0, DaysAhead).Select(today.AddDays)
                from shift in shifts
                let people = onShift.Where(a => a.Date == day && a.ShiftTemplateId == shift.Id).ToList()
                where people.All(a => a.EmployeeId != me) && ShiftWindow.On(day, shift.StartTime, shift.EndTime).StartUtc > now
                from gap in Staffing.Shortfalls(shift.Needs.Select(n => new StaffingNeed(n.Department, n.MinStaff)),
                    people.Select(a => departments.TryGetValue(a.EmployeeId, out var dep) ? dep : (Department?)null))
                where gap.Department == myDepartment
                select new OpenShiftDto(day, shift.Id, shift.Name, shift.StartTime, shift.EndTime, gap.Department,
                    gap.Required - gap.Assigned, claimed.Contains((day, shift.Id))))
            .ToList();
    }
}
