namespace Cenvo.SharedKernel;

/// <summary>The pay period is a calendar month (Vietnam dates). Any day of the month names it.</summary>
public static class PayPeriod
{
    public const string InvalidMonth = "Tháng không hợp lệ.";

    /// <summary>First and last day (inclusive) of the month containing <paramref name="day"/>.</summary>
    public static (DateOnly First, DateOnly Last) Of(DateOnly day)
    {
        if (day.Year is < 2000 or > 2100) throw new BusinessException(InvalidMonth);
        var first = new DateOnly(day.Year, day.Month, 1);
        return (first, first.AddMonths(1).AddDays(-1));
    }

    public static DateOnly FirstDay(DateOnly day) => Of(day).First;
}
