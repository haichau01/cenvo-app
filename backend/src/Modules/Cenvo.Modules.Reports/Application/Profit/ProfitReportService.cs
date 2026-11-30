using Cenvo.Modules.Organization.Domain;

namespace Cenvo.Modules.Reports.Application.Profit;

/// <summary>
/// Net profit per month and branch: gross profit of café + wash + appliances, minus payroll, equipment work, depreciation,
/// stock losses and manual cash-book payments, plus manual cash-book receipts.
/// </summary>
public class ProfitReportService(AppDbContext db, SalesFiguresQueryService sales, ExpenseQueryService expenses,
    MonthlyCostQueryService monthly)
{
    public const string UnallocatedName = "Lương chưa phân bổ chi nhánh";

    public async Task<ProfitReport> Monthly(DateOnly from, DateOnly to, CancellationToken ct)
    {
        var months = ReportPeriod.Months(from, to);
        var firstDay = months[0];
        var lastDay = months[^1].AddMonths(1).AddDays(-1);
        var (fromUtc, toUtc) = ReportPeriod.Utc(firstDay, lastDay);

        var lines = (await sales.Daily(fromUtc, toUtc, ct))
            .Select(d => (d.BranchId, Month: MonthOf(d.Date), Line: ProfitLine.Zero with { Sales = d.Figures }))
            .Concat((await expenses.Daily(firstDay, lastDay, ct)).Select(e => (e.BranchId, Month: MonthOf(e.Date),
                Line: ProfitLine.Zero with
                {
                    EquipmentWork = e.EquipmentWork, StockLoss = e.StockLoss, OtherExpense = e.OtherExpense, OtherIncome = e.OtherIncome,
                })))
            .Concat((await monthly.Payroll(months, ct)).Select(c => (c.BranchId, c.Month, Line: ProfitLine.Zero with { Payroll = c.Amount })))
            .Concat((await monthly.Depreciation(months, ct)).Select(c => (c.BranchId, c.Month, Line: ProfitLine.Zero with { Depreciation = c.Amount })))
            .ToList();

        var locked = (await monthly.LockedMonths(months, ct)).ToHashSet();
        var names = await BranchNames(lines.Select(l => l.BranchId).Distinct().ToList(), ct);

        var branches = lines
            .GroupBy(l => l.BranchId)
            .Select(byBranch =>
            {
                var perMonth = months.Select(m => new ProfitMonth(m,
                    ProfitLine.Sum(byBranch.Where(l => l.Month == m).Select(l => l.Line)))).ToList();
                return new BranchProfit(byBranch.Key, names.GetValueOrDefault(byBranch.Key, UnallocatedName), perMonth,
                    ProfitLine.Sum(perMonth.Select(p => p.Line)));
            })
            .OrderBy(b => b.BranchId == Guid.Empty).ThenBy(b => b.BranchName)
            .ToList();

        var chainMonths = months.Select(m => new ProfitMonth(m,
            ProfitLine.Sum(lines.Where(l => l.Month == m).Select(l => l.Line)))).ToList();

        return new ProfitReport(
            Months: months.Select(m => new MonthInfo(m, locked.Contains(m))).ToList(),
            Branches: branches,
            ChainMonths: chainMonths,
            Total: ProfitLine.Sum(chainMonths.Select(m => m.Line)));
    }

    private static DateOnly MonthOf(DateOnly day) => new(day.Year, day.Month, 1);

    /// <summary>
    /// Names by id in a separate query. IgnoreQueryFilters only skips the soft-delete filter of branches (a closed branch
    /// still has history); the ids already come from branch-filtered data.
    /// </summary>
    private Task<Dictionary<Guid, string>> BranchNames(List<Guid> ids, CancellationToken ct) =>
        db.Set<Branch>().IgnoreQueryFilters().AsNoTracking()
            .Where(b => ids.Contains(b.Id))
            .ToDictionaryAsync(b => b.Id, b => b.Name, ct);
}
