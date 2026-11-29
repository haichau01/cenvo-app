namespace Cenvo.Modules.Attendance.Contracts;

/// <summary>Monthly work totals per person, for payroll.</summary>
public interface IMonthTimesheets
{
    /// <summary>
    /// Every person with punches or planned shifts in the month, in every branch the current user can see
    /// (payroll runs chain-wide, so one person's branches add up).
    /// </summary>
    Task<Dictionary<Guid, TimesheetTotals>> Month(DateOnly month, CancellationToken ct);
}
