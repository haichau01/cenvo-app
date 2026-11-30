using Cenvo.Modules.Attendance.Domain;
using Cenvo.Modules.CarWash.Application.Reports;

namespace Cenvo.Modules.Reports.Application.Insights;

public record StaffRow
{
    public required Guid EmployeeId { get; init; }
    public required string FullName { get; init; }
    public int WashTickets { get; init; }
    public decimal Commission { get; init; }
    /// <summary>Days with at least one counted punch at this branch.</summary>
    public int WorkDays { get; init; }
    public decimal WorkedHours { get; init; }
    /// <summary>Scheduled punches that started after the shift start.</summary>
    public int LateCount { get; init; }
}

public record StaffReport(DateOnly From, DateOnly To, List<StaffRow> Staff);

/// <summary>Per person in the current branch: washes and commission (by completion), hours and late arrivals (by work date).</summary>
public class StaffReportService(AppDbContext db, CommissionQueryService commissions)
{
    public async Task<StaffReport> Performance(DateOnly from, DateOnly to, CancellationToken ct)
    {
        ReportPeriod.EnsureDays(from, to);
        var washes = (await commissions.Summary(from, to, ct)).Staff;
        var attendance = await Attendance(from, to, ct);

        var rows = washes.Select(w => new StaffRow
            {
                EmployeeId = w.UserId, FullName = w.FullName, WashTickets = w.TicketCount, Commission = w.Commission,
            })
            .Concat(attendance)
            .GroupBy(r => r.EmployeeId)
            .Select(g => new StaffRow
            {
                EmployeeId = g.Key, FullName = g.First().FullName,
                WashTickets = g.Sum(r => r.WashTickets), Commission = g.Sum(r => r.Commission),
                WorkDays = g.Sum(r => r.WorkDays), WorkedHours = g.Sum(r => r.WorkedHours), LateCount = g.Sum(r => r.LateCount),
            })
            .OrderByDescending(r => r.WorkedHours).ThenBy(r => r.FullName)
            .ToList();
        return new StaffReport(from, to, rows);
    }

    /// <summary>Closed punches that count (no approval needed, or approved), grouped per person in SQL.</summary>
    private Task<List<StaffRow>> Attendance(DateOnly from, DateOnly to, CancellationToken ct) =>
        db.Set<AttendanceRecord>().AsNoTracking()
            .Where(r => r.WorkDate >= from && r.WorkDate <= to && r.CheckOutAt != null
                        && (r.Approval == ApprovalStatus.NotNeeded || r.Approval == ApprovalStatus.Approved))
            .GroupBy(r => r.EmployeeId)
            .Take(Limits.MaxListSize)
            .Select(g => new StaffRow
            {
                EmployeeId = g.Key,
                FullName = g.Max(r => r.EmployeeName)!,
                WorkDays = g.Select(r => r.WorkDate).Distinct().Count(),
                WorkedHours = (decimal)Math.Round(g.Sum(r => (r.CheckOutAt!.Value - r.CheckInAt).TotalMinutes) / 60, 1),
                LateCount = g.Count(r => r.ScheduledStart != null && r.CheckInAt >= r.ScheduledStart.Value.AddMinutes(1)),
            })
            .ToListAsync(ct);
}
