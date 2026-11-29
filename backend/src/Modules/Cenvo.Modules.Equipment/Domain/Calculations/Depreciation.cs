namespace Cenvo.Modules.Equipment.Domain.Calculations;

public record DepreciationState(decimal Monthly, int MonthsElapsed, decimal Accumulated, decimal BookValue);

/// <summary>
/// Straight-line monthly depreciation. The purchase month counts as a full month; a retired asset stops depreciating
/// after its retirement month. The last month absorbs the rounding so the total is exactly price − salvage.
/// </summary>
public static class Depreciation
{
    public static DepreciationState AsOf(decimal price, decimal salvage, int usefulMonths, DateOnly purchasedOn,
        DateOnly? retiredOn, DateOnly asOf)
    {
        var depreciable = Math.Max(price - salvage, 0);
        var monthly = usefulMonths <= 0 ? 0 : Math.Round(depreciable / usefulMonths, 0, MidpointRounding.AwayFromZero);
        var end = retiredOn != null && retiredOn < asOf ? retiredOn.Value : asOf;
        var elapsed = Math.Clamp(MonthIndex(end) - MonthIndex(purchasedOn) + 1, 0, Math.Max(usefulMonths, 0));
        var accumulated = elapsed == usefulMonths ? depreciable : Math.Min(monthly * elapsed, depreciable);
        return new DepreciationState(monthly, elapsed, accumulated, price - accumulated);
    }

    /// <summary>Depreciation charged in one calendar month (for the profit report).</summary>
    public static decimal ForMonth(decimal price, decimal salvage, int usefulMonths, DateOnly purchasedOn, DateOnly? retiredOn,
        int year, int month)
    {
        var monthStart = new DateOnly(year, month, 1);
        var thisMonth = AsOf(price, salvage, usefulMonths, purchasedOn, retiredOn, monthStart.AddMonths(1).AddDays(-1));
        var before = AsOf(price, salvage, usefulMonths, purchasedOn, retiredOn, monthStart.AddDays(-1));
        return thisMonth.Accumulated - before.Accumulated;
    }

    private static int MonthIndex(DateOnly d) => d.Year * 12 + d.Month - 1;
}
