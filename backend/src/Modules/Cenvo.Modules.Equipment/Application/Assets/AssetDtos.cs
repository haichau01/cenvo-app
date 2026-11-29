namespace Cenvo.Modules.Equipment.Application.Assets;

public record AssetInput(
    string Code, string Name, string? Category, string? SerialNumber, string? Supplier, DateOnly PurchasedOn,
    decimal PurchasePrice, decimal SalvageValue, int UsefulMonths, DateOnly? WarrantyUntil, string? Note,
    // Hour-meter reading when the machine is entered (create only).
    decimal? OpeningRunHours);

public record RetireInput(DateOnly RetiredOn, string Reason);
/// <summary>Sets the total run time to the machine's hour-meter reading.</summary>
public record RunReadingInput(decimal RunHours, string Note);
public record UsageInput(Guid OfferingId, int Minutes);
public record PlanInput(string Name, int? IntervalDays, int? IntervalRunHours, bool IsActive);

/// <remarks>Run hours and depreciation are computed after the query (pure functions), hence a plain record.</remarks>
public record AssetListItemDto(
    Guid Id, string Code, string Name, string? Category, AssetStatus Status, DateOnly PurchasedOn, decimal PurchasePrice,
    DateOnly? WarrantyUntil, decimal RunHours, decimal MonthlyDepreciation, decimal BookValue, int OpenRepairs,
    MaintenanceDue Maintenance);

public record AssetOptionDto
{
    public required Guid Id { get; init; }
    public required string Code { get; init; }
    public required string Name { get; init; }
    public required AssetStatus Status { get; init; }
}

public record UsageDto(Guid OfferingId, string OfferingName, int Minutes);

public record PlanDto(
    Guid Id, string Name, int? IntervalDays, int? IntervalRunHours, bool IsActive, DateOnly? LastDoneOn,
    DateOnly? DueOn, int? DaysLeft, decimal? DueAtRunHours, decimal? RunHoursLeft, MaintenanceDue Status);

public record RunEntryDto
{
    public required Guid Id { get; init; }
    public required DateTime At { get; init; }
    public required int Minutes { get; init; }
    public required RunSource Source { get; init; }
    public required string? RefCode { get; init; }
    public required string? Note { get; init; }
}

public record AssetDetailDto(
    Guid Id, string Code, string Name, string? Category, string? SerialNumber, string? Supplier, AssetStatus Status,
    DateOnly PurchasedOn, decimal PurchasePrice, decimal SalvageValue, int UsefulMonths, DateOnly? WarrantyUntil,
    DateOnly? RetiredOn, string? RetireReason, string? Note, decimal RunHours, DepreciationState Depreciation,
    List<UsageDto> Usages, List<PlanDto> Plans, List<RunEntryDto> RecentRuns);

/// <summary>One plan that needs attention, for the "sắp đến hạn / quá hạn" list.</summary>
public record DueMaintenanceDto(
    Guid PlanId, string PlanName, Guid AssetId, string AssetCode, string AssetName, DateOnly? DueOn, int? DaysLeft,
    decimal? RunHoursLeft, MaintenanceDue Status);
