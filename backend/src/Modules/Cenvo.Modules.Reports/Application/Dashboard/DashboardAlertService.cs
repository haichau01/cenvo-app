using System.Globalization;
using Cenvo.Modules.CarWash.Application.Reminders;
using Cenvo.Modules.CarWash.Domain;
using Cenvo.Modules.Equipment.Application.Assets;
using Cenvo.Modules.Equipment.Domain;
using Cenvo.Modules.Inventory.Application.Stock;
using Cenvo.Modules.Retail.Application.Cash;

namespace Cenvo.Modules.Reports.Application.Dashboard;

/// <summary>What needs attention in the current branch, reusing each module's own read query (Reports only reads).</summary>
public class DashboardAlertService(StockQueryService stock, AssetQueryService assets, ReminderQueryService reminders,
    DebtQueryService debts)
{
    private const int ShownPerGroup = 5;
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    public async Task<List<AlertGroup>> ForCurrentBranch(DateOnly today, CancellationToken ct)
    {
        var lowStock = await stock.LowStock(ct);
        var maintenance = await assets.Due(ct);
        var packages = (await reminders.Due(ct))
            .Where(r => r.Reason.Kind is ReminderKind.MembershipExpiring or ReminderKind.MembershipLowUses)
            .ToList();
        var overdueBefore = VnTime.StartOfDayUtc(today.AddDays(-DebtAging.OverdueAfterDays));
        var overdue = (await debts.Receivables(ct)).Where(r => r.OldestInvoiceAt < overdueBefore).ToList();

        return
        [
            Group(AlertKind.LowStock, lowStock,
                b => new AlertItem(b.ProductName, $"{b.WarehouseName}: còn {Number(b.Quantity)} {b.UnitName}, tối thiểu {Number(b.MinStock)}")),
            Group(AlertKind.MaintenanceDue, maintenance,
                m => new AlertItem($"{m.AssetCode} · {m.PlanName}", MaintenanceDetail(m))),
            Group(AlertKind.MembershipExpiring, packages,
                p => new AlertItem($"{p.Reason.CustomerName} · {p.Reason.PackageName}", PackageDetail(p.Reason))),
            Group(AlertKind.OverdueDebt, overdue,
                d => new AlertItem(d.CustomerName, $"Nợ {Number(d.Debt)}đ từ {VnTime.ToLocal(d.OldestInvoiceAt):dd/MM/yyyy}")),
        ];
    }

    private static AlertGroup Group<T>(AlertKind kind, IReadOnlyCollection<T> items, Func<T, AlertItem> describe) =>
        new(kind, items.Count, items.Take(ShownPerGroup).Select(describe).ToList());

    private static string MaintenanceDetail(DueMaintenanceDto m) => m.Status == MaintenanceDue.Overdue
        ? m.DueOn is { } due ? $"Quá hạn từ {due:dd/MM/yyyy}" : "Quá hạn theo giờ chạy"
        : m.DueOn is { } soon ? $"Đến hạn {soon:dd/MM/yyyy}" : $"Còn {Number(m.RunHoursLeft ?? 0)} giờ chạy";

    private static string PackageDetail(DueReminderRow r) => r.Kind == ReminderKind.MembershipExpiring && r.ExpiresAt is { } at
        ? $"Hết hạn {VnTime.ToLocal(at):dd/MM/yyyy}"
        : $"Còn {r.RemainingUses ?? 0} lượt";

    private static string Number(decimal value) => value.ToString("#,##0.###", Vi);
}
