namespace Cenvo.Modules.Equipment.Application.Assets;

/// <summary>Periodic maintenance plans of a machine. Stopped plans stay for history (isActive = false), never deleted.</summary>
public class PlanService(AppDbContext db)
{
    public async Task<Guid> Create(Guid assetId, PlanInput input, CancellationToken ct)
    {
        var asset = await db.LoadAsset(assetId, ct);
        var plan = MaintenancePlan.Start(asset, VnTime.Today, await db.RunMinutes(assetId, ct));
        plan.Update(input.Name, input.IntervalDays, input.IntervalRunHours, input.IsActive);
        db.Add(plan);
        await db.SaveChangesAsync(ct);
        return plan.Id;
    }

    public async Task Update(Guid planId, PlanInput input, CancellationToken ct)
    {
        var plan = await db.Set<MaintenancePlan>().FirstOrDefaultAsync(p => p.Id == planId, ct) ?? throw new NotFoundException("hạng mục bảo trì", planId);
        plan.Update(input.Name, input.IntervalDays, input.IntervalRunHours, input.IsActive);
        await db.SaveChangesAsync(ct);
    }
}
