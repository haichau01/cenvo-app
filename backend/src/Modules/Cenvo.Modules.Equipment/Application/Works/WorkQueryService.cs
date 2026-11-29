using Cenvo.Modules.Equipment.Application.Assets;

namespace Cenvo.Modules.Equipment.Application.Works;

public class WorkQueryService(AppDbContext db)
{
    private const int MaxRows = 200;

    /// <summary>Newest first. Dates filter on the report day (Vietnam time).</summary>
    public Task<List<WorkListItemDto>> List(WorkFilter f, CancellationToken ct)
    {
        var works = db.Set<AssetWork>().AsNoTracking();
        if (f.Status != null) works = works.Where(w => w.Status == f.Status);
        if (f.Kind != null) works = works.Where(w => w.Kind == f.Kind);
        if (f.AssetId != null) works = works.Where(w => w.AssetId == f.AssetId);
        if (f.From != null)
        {
            var fromUtc = VnTime.StartOfDayUtc(f.From.Value);
            works = works.Where(w => w.ReportedAt >= fromUtc);
        }
        if (f.To != null)
        {
            var toUtc = VnTime.StartOfDayUtc(f.To.Value.AddDays(1));
            works = works.Where(w => w.ReportedAt < toUtc);
        }

        return (from work in works
                join asset in db.Set<Asset>() on work.AssetId equals asset.Id
                orderby work.ReportedAt descending
                select new WorkListItemDto
                {
                    Id = work.Id,
                    Code = work.Code,
                    Kind = work.Kind,
                    Status = work.Status,
                    AssetId = work.AssetId,
                    AssetCode = asset.Code,
                    AssetName = asset.Name,
                    Title = work.Title,
                    StopsMachine = work.StopsMachine,
                    ReportedAt = work.ReportedAt,
                    ReportedByName = work.ReportedByName,
                    AssigneeName = work.AssigneeName,
                    DoneOn = work.DoneOn,
                    TotalCost = work.TotalCost,
                })
            .Take(MaxRows)
            .ToListAsync(ct);
    }

    public async Task<WorkDetailDto> Detail(Guid id, CancellationToken ct)
    {
        var w = await db.Set<AssetWork>().AsNoTracking().Include(x => x.Parts).FirstOrDefaultAsync(x => x.Id == id, ct)
                ?? throw new NotFoundException("phiếu", id);
        var asset = await db.Set<Asset>().AsNoTracking().Where(a => a.Id == w.AssetId)
            .Select(a => new { a.Code, a.Name }).FirstAsync(ct);
        var parts = w.Parts.Select(p => new WorkPartDto(p.ProductId, p.ProductName, p.UnitId, p.Quantity, p.BaseQuantity, p.Amount))
            .ToList();
        return new WorkDetailDto(w.Id, w.Code, w.Kind, w.Status, w.AssetId, asset.Code, asset.Name, w.PlanId, w.Title,
            w.Description, w.StopsMachine, w.ReportedAt, w.ReportedByName, w.AssigneeName, w.AssignedAt, w.DoneOn,
            w.RunMinutesAtDone == null ? null : AssetQueries.ToHours(w.RunMinutesAtDone.Value), w.LaborCost, w.PartsCost,
            w.TotalCost, w.Note, w.CancelledAt, w.CancelReason, w.CancelledByName, parts);
    }
}
