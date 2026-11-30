using Cenvo.Modules.Attendance.Domain;
using Cenvo.Modules.Equipment.Domain;
using Cenvo.Modules.Organization.Domain;
using Cenvo.Modules.Payroll.Domain;

namespace Cenvo.Modules.Reports.Application.Profit;

/// <summary>A month-dated cost of one branch. <see cref="BranchId"/> is <see cref="Guid.Empty"/> when no branch could take it.</summary>
public record BranchMonthCost(Guid BranchId, DateOnly Month, decimal Amount);

/// <summary>Costs charged per month: locked payroll (split by worked hours) and straight-line depreciation.</summary>
public class MonthlyCostQueryService(AppDbContext db, ICurrentUser user)
{
    /// <summary>Months (first days) that have a locked payroll.</summary>
    public Task<List<DateOnly>> LockedMonths(IReadOnlyCollection<DateOnly> months, CancellationToken ct) =>
        db.Set<MonthlyPayroll>().AsNoTracking()
            .Where(p => p.Status == PayrollStatus.Locked && months.Contains(p.Month))
            .Select(p => p.Month)
            .ToListAsync(ct);

    /// <summary>
    /// Labour cost of each locked month = base + allowance + overtime + bonus − penalty. Commission is left out: the wash
    /// gross profit already pays it. Each payslip is split over branches by worked minutes; only the visible branches are kept.
    /// </summary>
    public async Task<List<BranchMonthCost>> Payroll(IReadOnlyCollection<DateOnly> months, CancellationToken ct)
    {
        var slips = await db.Set<MonthlyPayroll>().AsNoTracking()
            .Where(p => p.Status == PayrollStatus.Locked && months.Contains(p.Month))
            .SelectMany(p => p.Payslips.Select(s => new
            {
                p.Month, s.EmployeeId,
                Cost = s.BasePay + s.AllowancePay + s.OvertimePay + s.Bonus - s.Penalty,
            }))
            .ToListAsync(ct);
        if (slips.Count == 0) return [];

        var employeeIds = slips.Select(s => s.EmployeeId).Distinct().ToList();
        var minutes = await WorkedMinutes(employeeIds, months, ct);
        var assigned = await AssignedBranches(employeeIds, ct);

        return slips
            .SelectMany(s =>
            {
                var shares = PayrollSplit.Split(s.Cost,
                    minutes.GetValueOrDefault((s.EmployeeId, s.Month)) ?? new Dictionary<Guid, int>(),
                    assigned.GetValueOrDefault(s.EmployeeId) ?? []);
                return shares.Count == 0
                    ? [new BranchMonthCost(Guid.Empty, s.Month, s.Cost)]
                    : shares.Select(x => new BranchMonthCost(x.Key, s.Month, x.Value));
            })
            .Where(c => IsVisible(c.BranchId))
            .ToList();
    }

    /// <summary>Depreciation of each visible asset in each month (pure straight-line calculation).</summary>
    public async Task<List<BranchMonthCost>> Depreciation(IReadOnlyCollection<DateOnly> months, CancellationToken ct)
    {
        var lastDay = months.Max().AddMonths(1).AddDays(-1);
        var assets = await db.Set<Asset>().AsNoTracking()
            .Where(a => a.PurchasedOn <= lastDay && a.UsefulMonths > 0)
            .Select(a => new { a.BranchId, a.PurchasePrice, a.SalvageValue, a.UsefulMonths, a.PurchasedOn, a.RetiredOn })
            .ToListAsync(ct);

        return (from asset in assets
                from month in months
                let amount = Equipment.Domain.Calculations.Depreciation.ForMonth(asset.PurchasePrice, asset.SalvageValue,
                    asset.UsefulMonths, asset.PurchasedOn, asset.RetiredOn, month.Year, month.Month)
                where amount != 0
                select new BranchMonthCost(asset.BranchId, month, amount))
            .ToList();
    }

    /// <summary>Unallocated payroll (no branch at all) is shown only to the chain-wide view.</summary>
    private bool IsVisible(Guid branchId) =>
        user.IsAllBranches || (branchId != Guid.Empty && branchId == user.BranchId);

    /// <summary>
    /// Counted minutes per (employee, month) per branch, across EVERY branch: a branch's share of a salary depends on the
    /// hours worked elsewhere too. IgnoreQueryFilters is intended here — only totals per branch leave this method and the
    /// caller keeps just the visible branches.
    /// </summary>
    private async Task<Dictionary<(Guid EmployeeId, DateOnly Month), Dictionary<Guid, int>>> WorkedMinutes(
        List<Guid> employeeIds, IReadOnlyCollection<DateOnly> months, CancellationToken ct)
    {
        var first = months.Min();
        var last = months.Max().AddMonths(1);
        var rows = await db.Set<AttendanceRecord>().IgnoreQueryFilters().AsNoTracking()
            .Where(r => employeeIds.Contains(r.EmployeeId) && r.WorkDate >= first && r.WorkDate < last && r.CheckOutAt != null
                        && (r.Approval == ApprovalStatus.NotNeeded || r.Approval == ApprovalStatus.Approved))
            .GroupBy(r => new { r.EmployeeId, r.BranchId, r.WorkDate.Year, r.WorkDate.Month })
            .Select(g => new
            {
                g.Key.EmployeeId, g.Key.BranchId, g.Key.Year, g.Key.Month,
                Minutes = g.Sum(r => (r.CheckOutAt!.Value - r.CheckInAt).TotalMinutes),
            })
            .ToListAsync(ct);

        return rows
            .GroupBy(r => (r.EmployeeId, new DateOnly(r.Year, r.Month, 1)))
            .ToDictionary(g => g.Key, g => g.ToDictionary(r => r.BranchId, r => (int)Math.Round(r.Minutes)));
    }

    private async Task<Dictionary<Guid, List<Guid>>> AssignedBranches(List<Guid> employeeIds, CancellationToken ct)
    {
        var rows = await db.Set<UserBranch>().AsNoTracking()
            .Where(ub => employeeIds.Contains(ub.UserId))
            .Select(ub => new { ub.UserId, ub.BranchId })
            .ToListAsync(ct);
        return rows.GroupBy(r => r.UserId).ToDictionary(g => g.Key, g => g.Select(r => r.BranchId).ToList());
    }
}
