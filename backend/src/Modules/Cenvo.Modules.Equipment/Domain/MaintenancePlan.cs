namespace Cenvo.Modules.Equipment.Domain;

/// <summary>
/// Periodic maintenance of a machine (thay dầu máy nén khí mỗi 500 giờ, vệ sinh béc mỗi 30 ngày...).
/// Due when either interval is reached, counted from the last time it was done (or from when the plan started).
/// </summary>
public class MaintenancePlan : BaseEntity, IBranchScoped
{
    public Guid BranchId { get; set; }
    public Guid AssetId { get; set; }
    public string Name { get; set; } = "";
    public int? IntervalDays { get; set; }
    public int? IntervalRunHours { get; set; }
    public DateOnly StartOn { get; set; }
    public long StartRunMinutes { get; set; }
    public DateOnly? LastDoneOn { get; set; }
    public long? LastDoneRunMinutes { get; set; }
    public bool IsActive { get; set; } = true;

    public DateOnly BaselineOn => LastDoneOn ?? StartOn;
    public long BaselineRunMinutes => LastDoneRunMinutes ?? StartRunMinutes;

    public static MaintenancePlan Start(Asset asset, DateOnly today, long runMinutes)
    {
        asset.EnsureNotRetired();
        return new MaintenancePlan { BranchId = asset.BranchId, AssetId = asset.Id, StartOn = today, StartRunMinutes = runMinutes };
    }

    public void Update(string name, int? intervalDays, int? intervalRunHours, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new BusinessException(EquipmentErrors.PlanNameRequired);
        if (intervalDays is <= 0 || intervalRunHours is <= 0 || (intervalDays == null && intervalRunHours == null))
            throw new BusinessException(EquipmentErrors.PlanIntervalRequired);
        Name = name.Trim();
        IntervalDays = intervalDays;
        IntervalRunHours = intervalRunHours;
        IsActive = isActive;
    }

    public MaintenanceDueState DueState(DateOnly today, long runMinutes) =>
        MaintenanceSchedule.Evaluate(IntervalDays, IntervalRunHours, BaselineOn, BaselineRunMinutes, today, runMinutes);

    /// <summary>Only a later date moves the baseline (recording an older maintenance afterwards keeps the newer one).</summary>
    public void MarkDone(DateOnly on, long runMinutes)
    {
        if (!IsActive) throw new BusinessException(EquipmentErrors.PlanInactive);
        if (LastDoneOn != null && on < LastDoneOn) return;
        LastDoneOn = on;
        LastDoneRunMinutes = runMinutes;
    }

    /// <summary>After a maintenance is cancelled: the latest remaining one (or none → back to the start baseline).</summary>
    public void ResetLastDone(DateOnly? on, long? runMinutes)
    {
        LastDoneOn = on;
        LastDoneRunMinutes = on == null ? null : runMinutes;
    }
}
