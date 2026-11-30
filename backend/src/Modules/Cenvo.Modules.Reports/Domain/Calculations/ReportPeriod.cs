using Cenvo.Modules.Reports.Domain;

namespace Cenvo.Modules.Reports.Domain.Calculations;

/// <summary>Validated report periods (Vietnam dates).</summary>
public static class ReportPeriod
{
    public const int MaxMonths = 12;
    public const int MaxDays = 366;

    /// <summary>First day of every month from <paramref name="from"/> to <paramref name="to"/> (any day names its month).</summary>
    public static List<DateOnly> Months(DateOnly from, DateOnly to)
    {
        var first = PayPeriod.FirstDay(from);
        var last = PayPeriod.FirstDay(to);
        if (first > last) throw new BusinessException(ReportErrors.MonthRangeInvalid);
        var count = (last.Year - first.Year) * 12 + last.Month - first.Month + 1;
        if (count > MaxMonths) throw new BusinessException(ReportErrors.MonthRangeTooLong(MaxMonths));
        return Enumerable.Range(0, count).Select(first.AddMonths).ToList();
    }

    public static void EnsureDays(DateOnly from, DateOnly to)
    {
        if (from > to) throw new BusinessException(ReportErrors.DateRangeInvalid);
        if (to.DayNumber - from.DayNumber + 1 > MaxDays) throw new BusinessException(ReportErrors.DateRangeTooLong(MaxDays));
    }

    /// <summary>[start, end) in UTC for the Vietnam days from..to inclusive.</summary>
    public static (DateTime FromUtc, DateTime ToUtc) Utc(DateOnly from, DateOnly to) =>
        (VnTime.StartOfDayUtc(from), VnTime.StartOfDayUtc(to.AddDays(1)));
}
