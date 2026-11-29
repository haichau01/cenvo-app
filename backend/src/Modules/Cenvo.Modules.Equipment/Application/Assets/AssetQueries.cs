namespace Cenvo.Modules.Equipment.Application.Assets;

public static class AssetQueries
{
    public const decimal MinutesPerHour = 60m;

    public static decimal ToHours(long minutes) => Math.Round(minutes / MinutesPerHour, 1);

    /// <summary>Total run minutes per machine (sum of its ledger), one grouped query.</summary>
    public static Task<Dictionary<Guid, long>> RunMinutesByAsset(this AppDbContext db, IReadOnlyCollection<Guid> assetIds,
        CancellationToken ct) =>
        db.Set<AssetRunEntry>().AsNoTracking()
            .Where(r => assetIds.Contains(r.AssetId))
            .GroupBy(r => r.AssetId)
            .Select(g => new { AssetId = g.Key, Minutes = g.Sum(r => (long)r.Minutes) })
            .ToDictionaryAsync(x => x.AssetId, x => x.Minutes, ct);

    public static async Task<long> RunMinutes(this AppDbContext db, Guid assetId, CancellationToken ct) =>
        (await db.RunMinutesByAsset([assetId], ct)).GetValueOrDefault(assetId);

    public static async Task<Asset> LoadAsset(this AppDbContext db, Guid id, CancellationToken ct) =>
        await db.Set<Asset>().Include(a => a.Usages).FirstOrDefaultAsync(a => a.Id == id, ct)
        ?? throw new NotFoundException("thiết bị", id);

    public static DepreciationState Depreciation(this Asset a, DateOnly today) =>
        Domain.Calculations.Depreciation.AsOf(a.PurchasePrice, a.SalvageValue, a.UsefulMonths, a.PurchasedOn, a.RetiredOn, today);
}
