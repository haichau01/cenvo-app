namespace Cenvo.Modules.Schedule.Domain.Calculations;

public static class RequestRules
{
    /// <summary>Swaps and leave must be sent at least <paramref name="leadHours"/> before the shift starts (branch setting).</summary>
    public static void EnsureInTime(DateTime startsAt, DateTime now, int leadHours)
    {
        if (startsAt <= now) throw new BusinessException(ScheduleErrors.ShiftStarted);
        if (startsAt - now < TimeSpan.FromHours(leadHours)) throw new BusinessException(ScheduleErrors.TooLate(leadHours));
    }

    public static string Reason(string? text) =>
        string.IsNullOrWhiteSpace(text) ? throw new BusinessException(ScheduleErrors.ReasonRequired) : text.Trim();

    /// <summary>Nobody but the owner decides their own request.</summary>
    public static void EnsureNotOwn(Reviewer by, params Guid[] people)
    {
        if (!by.IsOwner && people.Contains(by.UserId)) throw new BusinessException(ScheduleErrors.OwnRequest);
    }
}

/// <summary>Paid annual leave, counted in minutes because leave is taken per shift (one day = 8 hours).</summary>
public static class LeaveAllowance
{
    public const int MinutesPerDay = 480;

    /// <summary>
    /// Paid leave a year gives: the annual days × months employed in that year (from the hire month) / 12, rounded down to
    /// whole days. No HR profile = none. Unused leave does not carry over.
    /// </summary>
    public static int EntitledMinutes(EmploymentPeriod? employment, int year)
    {
        if (employment == null || employment.HireDate.Year > year) return 0;
        var months = employment.HireDate.Year < year ? 12 : 12 - employment.HireDate.Month + 1;
        return employment.AnnualLeaveDays * months / 12 * MinutesPerDay;
    }
}
