namespace Cenvo.Modules.Equipment.Domain.Calculations;

/// <param name="DueOn">Null when the plan has no day interval.</param>
/// <param name="RunMinutesLeft">Null when the plan has no run-hour interval; negative when past due.</param>
public record MaintenanceDueState(DateOnly? DueOn, int? DaysLeft, long? DueAtRunMinutes, long? RunMinutesLeft, MaintenanceDue Status);

/// <summary>When a periodic maintenance is due: whichever of the day / run-hour intervals comes first.</summary>
public static class MaintenanceSchedule
{
    /// <summary>"Due soon" window for day intervals.</summary>
    public const int DueSoonDays = 7;
    /// <summary>"Due soon" window for run-hour intervals: the last 10% of the interval, at least one hour.</summary>
    public const decimal DueSoonRunFraction = 0.1m;

    public static MaintenanceDueState Evaluate(int? intervalDays, int? intervalRunHours, DateOnly baselineOn,
        long baselineRunMinutes, DateOnly today, long runMinutes)
    {
        DateOnly? dueOn = intervalDays is > 0 ? baselineOn.AddDays(intervalDays.Value) : null;
        int? daysLeft = dueOn == null ? null : dueOn.Value.DayNumber - today.DayNumber;
        long? dueAt = intervalRunHours is > 0 ? baselineRunMinutes + intervalRunHours.Value * 60L : null;
        long? minutesLeft = dueAt - runMinutes;

        var overdue = daysLeft < 0 || minutesLeft < 0;
        var soonWindow = intervalRunHours is > 0 ? Math.Max((long)(intervalRunHours.Value * 60 * DueSoonRunFraction), 60) : 0;
        var dueSoon = daysLeft <= DueSoonDays || minutesLeft <= soonWindow;
        var status = overdue ? MaintenanceDue.Overdue : dueSoon ? MaintenanceDue.DueSoon : MaintenanceDue.Ok;
        return new MaintenanceDueState(dueOn, daysLeft, dueAt, minutesLeft, status);
    }
}
