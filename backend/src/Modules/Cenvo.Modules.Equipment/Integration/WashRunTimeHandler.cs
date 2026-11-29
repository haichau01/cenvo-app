using Cenvo.Modules.CarWash.Domain;

namespace Cenvo.Modules.Equipment.Integration;

/// <summary>A vehicle finished washing → each machine its services use gets the services' fixed minutes (same transaction).</summary>
public class WashRunTimeHandler(AppDbContext db) : IDomainEventHandler<WashTicketCompleted>
{
    public async Task Handle(WashTicketCompleted e, CancellationToken ct)
    {
        var offeringIds = e.OfferingIds.Distinct().ToList();
        var usages = await (
                from asset in db.Set<Asset>()
                where asset.BranchId == e.BranchId && asset.Status != AssetStatus.Retired
                from usage in asset.Usages
                where offeringIds.Contains(usage.OfferingId)
                select new { usage.AssetId, usage.OfferingId, usage.Minutes })
            .AsNoTracking()
            .ToListAsync(ct);
        if (usages.Count == 0) return;

        // A service listed twice on the ticket runs the machine twice.
        var timesUsed = e.OfferingIds.GroupBy(id => id).ToDictionary(g => g.Key, g => g.Count());
        var entries = usages
            .GroupBy(u => u.AssetId)
            .Select(g => new AssetRunEntry
            {
                BranchId = e.BranchId, AssetId = g.Key, Minutes = g.Sum(u => u.Minutes * timesUsed[u.OfferingId]),
                Source = RunSource.Wash, RefId = e.TicketId, RefCode = e.Code, At = e.CompletedAt,
            });
        db.AddRange(entries);
    }
}
