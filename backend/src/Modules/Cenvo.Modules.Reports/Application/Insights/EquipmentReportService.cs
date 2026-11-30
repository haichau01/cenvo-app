using Cenvo.Modules.Equipment.Domain;
using EquipmentDepreciation = Cenvo.Modules.Equipment.Domain.Calculations.Depreciation;

namespace Cenvo.Modules.Reports.Application.Insights;

public record EquipmentRow
{
    public required Guid AssetId { get; init; }
    public required string Code { get; init; }
    public required string Name { get; init; }
    public required AssetStatus Status { get; init; }
    public decimal RunHours { get; init; }
    public int Repairs { get; init; }
    public decimal RepairCost { get; init; }
    public int Maintenances { get; init; }
    public decimal MaintenanceCost { get; init; }
    /// <summary>Charged in the calendar months the period touches.</summary>
    public decimal Depreciation { get; init; }
    /// <summary>Purchase price − depreciation up to the end of the period.</summary>
    public decimal BookValue { get; init; }
    public decimal TotalCost => RepairCost + MaintenanceCost + Depreciation;
}

public record EquipmentReport(DateOnly From, DateOnly To, List<EquipmentRow> Assets);

/// <summary>Per machine: run hours, finished repairs/maintenance and their cost, depreciation and book value.</summary>
public class EquipmentReportService(AppDbContext db)
{
    public async Task<EquipmentReport> Usage(DateOnly from, DateOnly to, CancellationToken ct)
    {
        ReportPeriod.EnsureDays(from, to);
        var (fromUtc, toUtc) = ReportPeriod.Utc(from, to);
        var assets = await db.Set<Asset>().AsNoTracking()
            .Where(a => a.PurchasedOn <= to && (a.RetiredOn == null || a.RetiredOn >= from))
            .OrderBy(a => a.Code)
            .Take(Limits.MaxListSize)
            .ToListAsync(ct);
        var minutes = await db.Set<AssetRunEntry>().AsNoTracking()
            .Where(e => e.At >= fromUtc && e.At < toUtc)
            .GroupBy(e => e.AssetId)
            .ToDictionaryAsync(g => g.Key, g => g.Sum(e => e.Minutes), ct);
        var works = await db.Set<AssetWork>().AsNoTracking()
            .Where(w => w.Status == WorkStatus.Done && w.DoneOn >= from && w.DoneOn <= to)
            .GroupBy(w => new { w.AssetId, w.Kind })
            .Select(g => new { g.Key.AssetId, g.Key.Kind, Count = g.Count(), Cost = g.Sum(w => w.TotalCost) })
            .ToListAsync(ct);
        var months = MonthsTouching(from, to);

        var rows = assets.Select(a =>
        {
            var repair = works.FirstOrDefault(w => w.AssetId == a.Id && w.Kind == WorkKind.Repair);
            var maintenance = works.FirstOrDefault(w => w.AssetId == a.Id && w.Kind == WorkKind.Maintenance);
            return new EquipmentRow
            {
                AssetId = a.Id, Code = a.Code, Name = a.Name, Status = a.Status,
                RunHours = Math.Round(minutes.GetValueOrDefault(a.Id) / 60m, 1),
                Repairs = repair?.Count ?? 0, RepairCost = repair?.Cost ?? 0,
                Maintenances = maintenance?.Count ?? 0, MaintenanceCost = maintenance?.Cost ?? 0,
                Depreciation = months.Sum(m => EquipmentDepreciation.ForMonth(a.PurchasePrice, a.SalvageValue, a.UsefulMonths,
                    a.PurchasedOn, a.RetiredOn, m.Year, m.Month)),
                BookValue = EquipmentDepreciation.AsOf(a.PurchasePrice, a.SalvageValue, a.UsefulMonths, a.PurchasedOn, a.RetiredOn, to).BookValue,
            };
        });
        return new EquipmentReport(from, to, rows.OrderByDescending(r => r.TotalCost).ThenBy(r => r.Code).ToList());
    }

    private static List<DateOnly> MonthsTouching(DateOnly from, DateOnly to)
    {
        var months = new List<DateOnly>();
        for (var m = new DateOnly(from.Year, from.Month, 1); m <= to; m = m.AddMonths(1)) months.Add(m);
        return months;
    }
}
