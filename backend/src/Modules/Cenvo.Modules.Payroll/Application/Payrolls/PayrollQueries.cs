namespace Cenvo.Modules.Payroll.Application.Payrolls;

internal static class PayrollQueries
{
    public static IQueryable<MonthlyPayroll> Locked(this IQueryable<MonthlyPayroll> payrolls) =>
        payrolls.Where(p => p.Status == PayrollStatus.Locked);

    /// <summary>Month of the latest locked payroll, if any.</summary>
    public static Task<DateOnly?> LatestLockedMonth(this AppDbContext db, CancellationToken ct) =>
        db.Set<MonthlyPayroll>().Locked().MaxAsync(p => (DateOnly?)p.Month, ct);
}

internal static class PayYear
{
    public static (DateOnly First, DateOnly Last) Months(int year)
    {
        if (year is < 2000 or > 2100) throw new BusinessException(PayPeriod.InvalidMonth);
        return (new DateOnly(year, 1, 1), new DateOnly(year, 12, 1));
    }
}
