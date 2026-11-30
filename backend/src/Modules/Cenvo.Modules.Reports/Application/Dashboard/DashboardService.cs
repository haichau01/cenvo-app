using Cenvo.Modules.Cafe.Domain;
using Cenvo.Modules.CarWash.Domain;
using Cenvo.Modules.Organization.Domain;
using Cenvo.Modules.Reports.Application.Profit;

namespace Cenvo.Modules.Reports.Application.Dashboard;

/// <summary>Home screen: today vs yesterday per branch, what is open now, and (for one branch) what needs attention.</summary>
public class DashboardService(AppDbContext db, ICurrentUser user, SalesFiguresQueryService sales, DashboardAlertService alerts)
{
    public async Task<DashboardDto> Today(CancellationToken ct)
    {
        var today = VnTime.Today;
        var yesterday = today.AddDays(-1);
        var (fromUtc, toUtc) = ReportPeriod.Utc(yesterday, today);
        var days = await sales.Daily(fromUtc, toUtc, ct);
        var live = await LiveByBranch(ct);
        var branches = await VisibleBranches(ct);

        var rows = branches
            .Select(b => new BranchToday(b.Id, b.Name,
                Today: SalesOn(days, b.Id, today),
                Yesterday: SalesOn(days, b.Id, yesterday),
                Live: live.GetValueOrDefault(b.Id) ?? new LiveCounts()))
            .ToList();

        return new DashboardDto(
            Today: today,
            Branches: rows,
            TodayTotal: SalesFigures.Sum(rows.Select(r => r.Today)),
            YesterdayTotal: SalesFigures.Sum(rows.Select(r => r.Yesterday)),
            Alerts: user.IsAllBranches ? null : await alerts.ForCurrentBranch(today, ct));
    }

    private static SalesFigures SalesOn(List<BranchDaySales> days, Guid branchId, DateOnly date) =>
        days.FirstOrDefault(d => d.BranchId == branchId && d.Date == date)?.Figures ?? SalesFigures.Zero;

    private record BranchName(Guid Id, string Name);

    /// <summary>The selected branch, or every active branch for the chain-wide admin.</summary>
    private Task<List<BranchName>> VisibleBranches(CancellationToken ct) =>
        db.Set<Branch>().AsNoTracking()
            .Where(b => user.IsAllBranches || b.Id == user.BranchId)
            .OrderBy(b => b.Name)
            .Select(b => new BranchName(b.Id, b.Name))
            .ToListAsync(ct);

    private async Task<Dictionary<Guid, LiveCounts>> LiveByBranch(CancellationToken ct)
    {
        var orders = await db.Set<CafeOrder>().AsNoTracking()
            .Where(o => o.Status == OrderStatus.Open)
            .GroupBy(o => o.BranchId)
            .Select(g => new { BranchId = g.Key, Count = g.Count(), Total = g.Sum(o => o.Total) })
            .ToDictionaryAsync(x => x.BranchId, ct);
        var cars = await db.Set<WashTicket>().AsNoTracking()
            .Where(t => t.Status == WashStatus.Waiting || t.Status == WashStatus.Washing || t.Status == WashStatus.Done)
            .GroupBy(t => new { t.BranchId, t.Status })
            .Select(g => new { g.Key.BranchId, g.Key.Status, Count = g.Count() })
            .ToListAsync(ct);

        return orders.Keys.Union(cars.Select(c => c.BranchId)).ToDictionary(id => id, id => new LiveCounts
        {
            OpenOrders = orders.GetValueOrDefault(id)?.Count ?? 0,
            OpenOrdersTotal = orders.GetValueOrDefault(id)?.Total ?? 0,
            CarsWaiting = cars.Where(c => c.BranchId == id && c.Status == WashStatus.Waiting).Sum(c => c.Count),
            CarsWashing = cars.Where(c => c.BranchId == id && c.Status == WashStatus.Washing).Sum(c => c.Count),
            CarsReady = cars.Where(c => c.BranchId == id && c.Status == WashStatus.Done).Sum(c => c.Count),
        });
    }
}
