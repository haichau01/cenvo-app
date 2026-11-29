using Cenvo.Modules.CarWash.Domain;

namespace Cenvo.Modules.Equipment.Integration;

/// <summary>A completed wash is cancelled → the run time it added is taken back (reversal entries, never edits).</summary>
public class WashRunTimeCancelledHandler(AppDbContext db) : IDomainEventHandler<WashTicketCancelled>
{
    public async Task Handle(WashTicketCancelled e, CancellationToken ct)
    {
        if (!e.WasCompleted) return;
        var remaining = await db.Set<AssetRunEntry>().AsNoTracking()
            .Where(r => r.RefId == e.TicketId && (r.Source == RunSource.Wash || r.Source == RunSource.WashCancelled))
            .GroupBy(r => new { r.BranchId, r.AssetId })
            .Select(g => new { g.Key.BranchId, g.Key.AssetId, Minutes = g.Sum(r => r.Minutes) })
            .Where(g => g.Minutes != 0)
            .ToListAsync(ct);

        var now = DateTime.UtcNow;
        db.AddRange(remaining.Select(r => new AssetRunEntry
        {
            BranchId = r.BranchId, AssetId = r.AssetId, Minutes = -r.Minutes, Source = RunSource.WashCancelled,
            RefId = e.TicketId, RefCode = e.Code, Note = Truncate(e.Reason), At = now,
        }));
    }

    // The wash cancel reason has no length limit; a long one must never block the cancellation.
    private static string Truncate(string reason) =>
        reason.Length <= AssetRunEntry.MaxNoteLength ? reason : reason[..AssetRunEntry.MaxNoteLength];
}
