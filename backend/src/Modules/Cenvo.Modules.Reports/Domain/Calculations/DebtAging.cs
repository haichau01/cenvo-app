namespace Cenvo.Modules.Reports.Domain.Calculations;

/// <summary>Age of money owed, counted in days since the invoice was issued.</summary>
public static class DebtAging
{
    /// <summary>A debt older than this many days is overdue (alerts on the dashboard).</summary>
    public const int OverdueAfterDays = 30;

    /// <summary>Upper bounds of the age buckets: ≤30, 31–60, 61–90 days; anything older is the last bucket.</summary>
    public static readonly int[] BucketDays = [30, 60, 90];

    /// <summary>UTC instant from which an invoice is at most <paramref name="days"/> days old.</summary>
    public static DateTime IssuedSinceUtc(DateOnly today, int days) => VnTime.StartOfDayUtc(today.AddDays(-days));
}
