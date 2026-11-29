namespace Cenvo.Modules.Retail.Domain.Calculations;

/// <summary>Warranty runs from the sale date (Vietnam time) for the product's number of months, inclusive of the last day.</summary>
public static class WarrantyPeriod
{
    /// <returns>Last day covered; the day before the sale when the product has no warranty.</returns>
    public static DateOnly Until(DateTime soldAtUtc, int months)
    {
        var soldOn = DateOnly.FromDateTime(VnTime.ToLocal(soldAtUtc));
        return months <= 0 ? soldOn.AddDays(-1) : soldOn.AddMonths(months).AddDays(-1);
    }

    public static bool Covers(DateOnly until, DateOnly day) => day <= until;
}
