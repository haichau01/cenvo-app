using Cenvo.Modules.Equipment.Application.Assets;

namespace Cenvo.Modules.Equipment.Application.Works;

/// <summary>Repairs (report → assign → complete) and maintenance records; cancelling returns parts to stock.</summary>
public class WorkService(AppDbContext db, ICurrentUser user, IDocumentNumberGenerator numbers, WorkPartsService parts)
{
    public async Task<Guid> ReportRepair(RepairReportInput input, CancellationToken ct)
    {
        var asset = await db.LoadAsset(input.AssetId, ct);
        var now = DateTime.UtcNow;
        var code = await numbers.Next(asset.BranchId, AssetWork.RepairCodePrefix, now, ct);
        var work = AssetWork.ReportRepair(asset, code, input.Title, input.Description, input.StopsMachine, now, user.UserId,
            user.FullName);
        db.Add(work);
        await db.SaveChangesAsync(ct);
        return work.Id;
    }

    public async Task Assign(Guid id, AssignInput input, CancellationToken ct)
    {
        var work = await Load(id, ct);
        work.Assign(input.AssigneeName, DateTime.UtcNow);
        await Save(ct);
    }

    public async Task CompleteRepair(Guid id, CompleteInput input, CancellationToken ct)
    {
        var work = await Load(id, ct);
        if (work.Kind != WorkKind.Repair) throw new NotFoundException("phiếu sửa chữa", id);
        await Complete(work, input.DoneOn, input.LaborCost, input.Note, input.Parts, ct);
        await RefreshAssetStatus(work, ct);
        await Save(ct);
    }

    public async Task<Guid> RecordMaintenance(MaintenanceInput input, CancellationToken ct)
    {
        var asset = await db.LoadAsset(input.AssetId, ct);
        var plan = input.PlanId == null
            ? null
            : await db.Set<MaintenancePlan>().FirstOrDefaultAsync(p => p.Id == input.PlanId, ct)
              ?? throw new NotFoundException("hạng mục bảo trì", input.PlanId);
        var now = DateTime.UtcNow;
        var code = await numbers.Next(asset.BranchId, AssetWork.MaintenanceCodePrefix, now, ct);
        var work = AssetWork.StartMaintenance(asset, plan, code, input.Title, now, user.UserId, user.FullName);
        db.Add(work);

        await Complete(work, input.DoneOn, input.LaborCost, input.Note, input.Parts, ct);
        plan?.MarkDone(input.DoneOn, work.RunMinutesAtDone ?? 0);
        await db.SaveChangesAsync(ct);
        return work.Id;
    }

    public async Task Cancel(Guid id, CancelWorkInput input, CancellationToken ct)
    {
        var work = await Load(id, ct);
        var wasDone = work.Cancel(input.Reason, user.FullName, DateTime.UtcNow);
        if (wasDone) await parts.Return(work, ct);
        if (wasDone && work.PlanId != null) await ResetPlan(work, ct);
        if (work.Kind == WorkKind.Repair) await RefreshAssetStatus(work, ct);
        await Save(ct);
    }

    private async Task Complete(AssetWork work, DateOnly doneOn, decimal laborCost, string? note, PartInput[] partInputs,
        CancellationToken ct)
    {
        var runMinutes = await db.RunMinutes(work.AssetId, ct);
        var issued = await parts.Issue(work, partInputs, ct);
        work.Complete(doneOn, laborCost, issued, runMinutes, note, DateTime.UtcNow, VnTime.Today);
    }

    /// <summary>The plan's baseline goes back to the latest maintenance that is still valid.</summary>
    private async Task ResetPlan(AssetWork cancelled, CancellationToken ct)
    {
        var plan = await db.Set<MaintenancePlan>().FirstAsync(p => p.Id == cancelled.PlanId, ct);
        var latest = await db.Set<AssetWork>().AsNoTracking()
            .Where(w => w.PlanId == plan.Id && w.Status == WorkStatus.Done && w.Id != cancelled.Id)
            .OrderByDescending(w => w.DoneOn).ThenByDescending(w => w.CompletedAt)
            .Select(w => new { w.DoneOn, w.RunMinutesAtDone })
            .FirstOrDefaultAsync(ct);
        plan.ResetLastDone(latest?.DoneOn, latest?.RunMinutesAtDone);
    }

    /// <summary>A machine is broken while any open repair says it stopped the machine.</summary>
    private async Task RefreshAssetStatus(AssetWork changed, CancellationToken ct)
    {
        var asset = await db.LoadAsset(changed.AssetId, ct);
        var othersStopped = await db.Set<AssetWork>().AnyAsync(w => w.AssetId == changed.AssetId && w.Id != changed.Id
            && w.StopsMachine && (w.Status == WorkStatus.Reported || w.Status == WorkStatus.InProgress), ct);
        if (othersStopped || (changed.IsOpen && changed.StopsMachine)) asset.MarkBroken();
        else asset.MarkWorking();
    }

    private async Task<AssetWork> Load(Guid id, CancellationToken ct) =>
        await db.Set<AssetWork>().Include(w => w.Parts).FirstOrDefaultAsync(w => w.Id == id, ct)
        ?? throw new NotFoundException("phiếu", id);

    private async Task Save(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessException(EquipmentErrors.WorkChanged);
        }
    }
}
