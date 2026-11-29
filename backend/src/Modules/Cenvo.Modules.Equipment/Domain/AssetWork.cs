using System.ComponentModel.DataAnnotations;

namespace Cenvo.Modules.Equipment.Domain;

/// <summary>
/// A maintenance or repair job on a machine (phiếu bảo trì / phiếu sửa chữa). Repairs go Reported → InProgress → Done;
/// maintenance is recorded already done. Never deleted: cancelled with a reason, parts go back to stock.
/// </summary>
public class AssetWork : BaseEntity, IBranchScoped
{
    public const string StockRefType = "AssetWork";
    public const string RepairCodePrefix = "SC";
    public const string MaintenanceCodePrefix = "BT";

    public Guid BranchId { get; set; }
    public string Code { get; set; } = "";
    public Guid AssetId { get; set; }
    public WorkKind Kind { get; set; }
    public WorkStatus Status { get; set; }
    public Guid? PlanId { get; set; }
    /// <summary>The fault reported, or the maintenance item.</summary>
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    /// <summary>The fault stopped the machine (asset shown as broken until the repair is closed).</summary>
    public bool StopsMachine { get; set; }
    public DateTime ReportedAt { get; set; }
    public Guid? ReportedBy { get; set; }
    public string ReportedByName { get; set; } = "";
    /// <summary>Who fixes it: a staff member or an outside technician / company.</summary>
    public string? AssigneeName { get; set; }
    public DateTime? AssignedAt { get; set; }
    public DateOnly? DoneOn { get; set; }
    public DateTime? CompletedAt { get; set; }
    public long? RunMinutesAtDone { get; set; }
    /// <summary>Labour, outside service fees, parts bought outside stock.</summary>
    public decimal LaborCost { get; set; }
    /// <summary>Cost of the parts taken from stock (moving-average cost at issue time).</summary>
    public decimal PartsCost { get; set; }
    public decimal TotalCost { get; set; }
    public string? Note { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancelReason { get; set; }
    public string? CancelledByName { get; set; }
    [Timestamp] public uint Version { get; set; }
    public List<AssetWorkPart> Parts { get; set; } = [];

    public bool IsOpen => Status is WorkStatus.Reported or WorkStatus.InProgress;

    public static AssetWork ReportRepair(Asset asset, string code, string title, string? description, bool stopsMachine,
        DateTime now, Guid? userId, string userName)
    {
        asset.EnsureNotRetired();
        var work = new AssetWork
        {
            BranchId = asset.BranchId, Code = code, AssetId = asset.Id, Kind = WorkKind.Repair, Status = WorkStatus.Reported,
            Title = RequireTitle(title), Description = Clean(description), StopsMachine = stopsMachine,
            ReportedAt = now, ReportedBy = userId, ReportedByName = userName,
        };
        if (stopsMachine) asset.MarkBroken();
        return work;
    }

    /// <summary>A maintenance is entered after it was done; <see cref="Complete"/> closes it in the same request.</summary>
    public static AssetWork StartMaintenance(Asset asset, MaintenancePlan? plan, string code, string? title, DateTime now,
        Guid? userId, string userName)
    {
        asset.EnsureNotRetired();
        if (plan != null && plan.AssetId != asset.Id) throw new BusinessException(EquipmentErrors.PlanOfOtherAsset);
        if (plan is { IsActive: false }) throw new BusinessException(EquipmentErrors.PlanInactive);
        return new AssetWork
        {
            BranchId = asset.BranchId, Code = code, AssetId = asset.Id, Kind = WorkKind.Maintenance, Status = WorkStatus.InProgress,
            PlanId = plan?.Id, Title = RequireTitle(string.IsNullOrWhiteSpace(title) ? plan?.Name : title),
            ReportedAt = now, ReportedBy = userId, ReportedByName = userName,
        };
    }

    public void Assign(string assigneeName, DateTime now)
    {
        EnsureOpen();
        if (string.IsNullOrWhiteSpace(assigneeName)) throw new BusinessException(EquipmentErrors.AssigneeRequired);
        AssigneeName = assigneeName.Trim();
        AssignedAt = now;
        Status = WorkStatus.InProgress;
    }

    public void Complete(DateOnly doneOn, decimal laborCost, IReadOnlyCollection<AssetWorkPart> parts, long runMinutes,
        string? note, DateTime now, DateOnly today)
    {
        EnsureOpen();
        if (laborCost < 0) throw new BusinessException(EquipmentErrors.InvalidCost);
        if (doneOn > today || (Kind == WorkKind.Repair && doneOn < DateOnly.FromDateTime(VnTime.ToLocal(ReportedAt))))
            throw new BusinessException(EquipmentErrors.DoneDateInvalid);

        Parts.Clear();
        Parts.AddRange(parts);
        LaborCost = Math.Round(laborCost, 0);
        PartsCost = Math.Round(parts.Sum(p => p.Amount), 0);
        TotalCost = LaborCost + PartsCost;
        DoneOn = doneOn;
        RunMinutesAtDone = runMinutes;
        Note = Clean(note);
        CompletedAt = now;
        Status = WorkStatus.Done;
    }

    /// <returns>True when the work was done (its parts had been issued and must be returned to stock).</returns>
    public bool Cancel(string reason, string byName, DateTime now)
    {
        if (Status == WorkStatus.Cancelled) throw new BusinessException(EquipmentErrors.WorkCancelled);
        if (string.IsNullOrWhiteSpace(reason)) throw new BusinessException(EquipmentErrors.CancelReasonRequired);
        var wasDone = Status == WorkStatus.Done;
        Status = WorkStatus.Cancelled;
        CancelReason = reason.Trim();
        CancelledByName = byName;
        CancelledAt = now;
        return wasDone;
    }

    private void EnsureOpen()
    {
        if (!IsOpen) throw new BusinessException(EquipmentErrors.WorkClosed);
    }

    private static string RequireTitle(string? title) =>
        string.IsNullOrWhiteSpace(title) ? throw new BusinessException(EquipmentErrors.TitleRequired) : title.Trim();

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
