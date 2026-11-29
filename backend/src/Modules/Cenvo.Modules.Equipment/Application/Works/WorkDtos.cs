namespace Cenvo.Modules.Equipment.Application.Works;

public record PartInput(Guid ProductId, Guid? UnitId, decimal Quantity);
public record RepairReportInput(Guid AssetId, string Title, string? Description, bool StopsMachine);
public record AssignInput(string AssigneeName);
public record CompleteInput(DateOnly DoneOn, decimal LaborCost, string? Note, PartInput[] Parts);
public record MaintenanceInput(Guid AssetId, Guid? PlanId, string? Title, DateOnly DoneOn, decimal LaborCost, string? Note,
    PartInput[] Parts);
public record CancelWorkInput(string Reason);

public record WorkFilter(WorkStatus? Status, WorkKind? Kind, Guid? AssetId, DateOnly? From, DateOnly? To);

/// <remarks>Built in SQL → init properties.</remarks>
public record WorkListItemDto
{
    public required Guid Id { get; init; }
    public required string Code { get; init; }
    public required WorkKind Kind { get; init; }
    public required WorkStatus Status { get; init; }
    public required Guid AssetId { get; init; }
    public required string AssetCode { get; init; }
    public required string AssetName { get; init; }
    public required string Title { get; init; }
    public required bool StopsMachine { get; init; }
    public required DateTime ReportedAt { get; init; }
    public required string ReportedByName { get; init; }
    public required string? AssigneeName { get; init; }
    public required DateOnly? DoneOn { get; init; }
    public required decimal TotalCost { get; init; }
}

public record WorkPartDto(Guid ProductId, string ProductName, Guid? UnitId, decimal Quantity, decimal BaseQuantity, decimal Amount);

public record WorkDetailDto(
    Guid Id, string Code, WorkKind Kind, WorkStatus Status, Guid AssetId, string AssetCode, string AssetName, Guid? PlanId,
    string Title, string? Description, bool StopsMachine, DateTime ReportedAt, string ReportedByName, string? AssigneeName,
    DateTime? AssignedAt, DateOnly? DoneOn, decimal? RunHoursAtDone, decimal LaborCost, decimal PartsCost, decimal TotalCost,
    string? Note, DateTime? CancelledAt, string? CancelReason, string? CancelledByName, List<WorkPartDto> Parts);
