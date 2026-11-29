namespace Cenvo.Modules.Equipment.Application.Assets;

/// <summary>Machine lists and detail. Run hours, depreciation and due dates come from pure functions after small queries.</summary>
public class AssetQueryService(AppDbContext db)
{
    private const int RecentRuns = 30;

    public async Task<List<AssetListItemDto>> List(bool includeRetired, CancellationToken ct)
    {
        var assets = await db.Set<Asset>().AsNoTracking()
            .Where(a => includeRetired || a.Status != AssetStatus.Retired)
            .OrderBy(a => a.Code)
            .Take(Limits.MaxListSize)
            .ToListAsync(ct);
        var ids = assets.Select(a => a.Id).ToList();
        var runMinutes = await db.RunMinutesByAsset(ids, ct);
        var plans = await ActivePlans(ids, ct);
        var openRepairs = await db.Set<AssetWork>().AsNoTracking()
            .Where(w => ids.Contains(w.AssetId) && w.Kind == WorkKind.Repair
                        && (w.Status == WorkStatus.Reported || w.Status == WorkStatus.InProgress))
            .GroupBy(w => w.AssetId)
            .Select(g => new { AssetId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.AssetId, x => x.Count, ct);

        var today = VnTime.Today;
        return assets.Select(a =>
        {
            var minutes = runMinutes.GetValueOrDefault(a.Id);
            var depreciation = a.Depreciation(today);
            var worstDue = a.IsRetired ? MaintenanceDue.Ok : plans.Where(p => p.AssetId == a.Id)
                .Select(p => p.DueState(today, minutes).Status).DefaultIfEmpty(MaintenanceDue.Ok).Max();
            return new AssetListItemDto(a.Id, a.Code, a.Name, a.Category, a.Status, a.PurchasedOn, a.PurchasePrice,
                a.WarrantyUntil, AssetQueries.ToHours(minutes), depreciation.Monthly, depreciation.BookValue,
                openRepairs.GetValueOrDefault(a.Id), worstDue);
        }).ToList();
    }

    /// <summary>Machines staff can report a fault on.</summary>
    public Task<List<AssetOptionDto>> Options(CancellationToken ct) =>
        db.Set<Asset>().AsNoTracking()
            .Where(a => a.Status != AssetStatus.Retired)
            .OrderBy(a => a.Name)
            .Take(Limits.MaxListSize)
            .Select(a => new AssetOptionDto { Id = a.Id, Code = a.Code, Name = a.Name, Status = a.Status })
            .ToListAsync(ct);

    public async Task<AssetDetailDto> Detail(Guid id, CancellationToken ct)
    {
        var a = await db.Set<Asset>().AsNoTracking().Include(x => x.Usages).FirstOrDefaultAsync(x => x.Id == id, ct)
                ?? throw new NotFoundException("thiết bị", id);
        var minutes = await db.RunMinutes(id, ct);
        var today = VnTime.Today;

        var offeringIds = a.Usages.Select(u => u.OfferingId).ToList();
        var offeringNames = await db.Set<CarWash.Domain.WashOffering>().AsNoTracking()
            .IgnoreQueryFilters() // chain-wide catalog (no branch filter): show the name of a soft-deleted service too
            .Where(o => offeringIds.Contains(o.Id))
            .ToDictionaryAsync(o => o.Id, o => o.Name, ct);
        var usages = a.Usages.Select(u => new UsageDto(u.OfferingId, offeringNames.GetValueOrDefault(u.OfferingId, "?"), u.Minutes))
            .OrderBy(u => u.OfferingName).ToList();

        var plans = await db.Set<MaintenancePlan>().AsNoTracking()
            .Where(p => p.AssetId == id).OrderByDescending(p => p.IsActive).ThenBy(p => p.Name).ToListAsync(ct);
        var runs = await db.Set<AssetRunEntry>().AsNoTracking()
            .Where(r => r.AssetId == id)
            .OrderByDescending(r => r.At)
            .Take(RecentRuns)
            .Select(r => new RunEntryDto { Id = r.Id, At = r.At, Minutes = r.Minutes, Source = r.Source, RefCode = r.RefCode, Note = r.Note })
            .ToListAsync(ct);

        return new AssetDetailDto(a.Id, a.Code, a.Name, a.Category, a.SerialNumber, a.Supplier, a.Status, a.PurchasedOn,
            a.PurchasePrice, a.SalvageValue, a.UsefulMonths, a.WarrantyUntil, a.RetiredOn, a.RetireReason, a.Note,
            AssetQueries.ToHours(minutes), a.Depreciation(today), usages, plans.Select(p => ToDto(p, today, minutes)).ToList(), runs);
    }

    /// <summary>Active plans that are due soon or overdue, most urgent first.</summary>
    public async Task<List<DueMaintenanceDto>> Due(CancellationToken ct)
    {
        var rows = await (
                from plan in db.Set<MaintenancePlan>()
                join asset in db.Set<Asset>() on plan.AssetId equals asset.Id
                where plan.IsActive && asset.Status != AssetStatus.Retired
                select new { Plan = plan, asset.Code, asset.Name })
            .AsNoTracking()
            .Take(Limits.MaxListSize)
            .ToListAsync(ct);
        var runMinutes = await db.RunMinutesByAsset(rows.Select(r => r.Plan.AssetId).Distinct().ToList(), ct);

        var today = VnTime.Today;
        return rows
            .Select(r => (r, State: r.Plan.DueState(today, runMinutes.GetValueOrDefault(r.Plan.AssetId))))
            .Where(x => x.State.Status != MaintenanceDue.Ok)
            .OrderByDescending(x => x.State.Status).ThenBy(x => x.State.DaysLeft ?? int.MaxValue)
            .Select(x => new DueMaintenanceDto(x.r.Plan.Id, x.r.Plan.Name, x.r.Plan.AssetId, x.r.Code, x.r.Name,
                x.State.DueOn, x.State.DaysLeft, HoursOrNull(x.State.RunMinutesLeft), x.State.Status))
            .ToList();
    }

    private Task<List<MaintenancePlan>> ActivePlans(List<Guid> assetIds, CancellationToken ct) =>
        db.Set<MaintenancePlan>().AsNoTracking().Where(p => p.IsActive && assetIds.Contains(p.AssetId)).ToListAsync(ct);

    private static PlanDto ToDto(MaintenancePlan p, DateOnly today, long minutes)
    {
        var state = p.DueState(today, minutes);
        return new PlanDto(p.Id, p.Name, p.IntervalDays, p.IntervalRunHours, p.IsActive, p.LastDoneOn, state.DueOn, state.DaysLeft,
            HoursOrNull(state.DueAtRunMinutes), HoursOrNull(state.RunMinutesLeft), p.IsActive ? state.Status : MaintenanceDue.Ok);
    }

    private static decimal? HoursOrNull(long? minutes) => minutes == null ? null : AssetQueries.ToHours(minutes.Value);
}
