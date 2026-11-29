namespace Cenvo.Modules.Schedule.Application.Requests;

public record AvailabilityInput(DateOnly Date, TimeOnly? FromTime, TimeOnly? ToTime, string? Note);
public record ClaimInput(Guid ShiftTemplateId, DateOnly Date);
/// <param name="ToAssignmentId">The colleague's shift taken in exchange; null = give the shift away.</param>
public record SwapInput(Guid AssignmentId, Guid ToEmployeeId, Guid? ToAssignmentId, string? Note);
public record LeaveRequestInput(Guid[] AssignmentIds, string Reason);
public record RejectRequestInput(string Reason);

/// <remarks>Built in SQL → init properties.</remarks>
public record AvailabilityDto
{
    public required Guid EmployeeId { get; init; }
    public string EmployeeName { get; init; } = "";
    public required DateOnly Date { get; init; }
    public required TimeOnly? FromTime { get; init; }
    public required TimeOnly? ToTime { get; init; }
    public required string? Note { get; init; }
}

/// <remarks>Built in SQL → init properties.</remarks>
public record ClaimDto
{
    public required Guid Id { get; init; }
    public required Guid EmployeeId { get; init; }
    public required string EmployeeName { get; init; }
    public required DateOnly Date { get; init; }
    public required string ShiftName { get; init; }
    public required DateTime StartsAt { get; init; }
    public required RequestStatus Status { get; init; }
    public required string? ReviewedByName { get; init; }
    public required string? ReviewNote { get; init; }
}

/// <remarks>Built in SQL → init properties.</remarks>
public record SwapDto
{
    public required Guid Id { get; init; }
    public required Guid FromEmployeeId { get; init; }
    public required string FromEmployeeName { get; init; }
    public required DateOnly Date { get; init; }
    public required string ShiftName { get; init; }
    public required DateTime StartsAt { get; init; }
    public required Guid ToEmployeeId { get; init; }
    public required string ToEmployeeName { get; init; }
    public required DateOnly? ToDate { get; init; }
    public required string? ToShiftName { get; init; }
    public required string? Note { get; init; }
    public required SwapStatus Status { get; init; }
    public required string? ReviewedByName { get; init; }
    public required string? ReviewNote { get; init; }
}

/// <remarks>Built in SQL → init properties.</remarks>
public record LeaveDto
{
    public required Guid Id { get; init; }
    public required Guid EmployeeId { get; init; }
    public required string EmployeeName { get; init; }
    public required DateOnly Date { get; init; }
    public required string ShiftName { get; init; }
    public required DateTime StartsAt { get; init; }
    public required int Minutes { get; init; }
    public required string Reason { get; init; }
    public required RequestStatus Status { get; init; }
    public required bool IsPaid { get; init; }
    public required string? ReviewedByName { get; init; }
    public required string? ReviewNote { get; init; }
    /// <summary>Paid leave the person has left this year (manager's inbox only).</summary>
    public int? PaidMinutesLeft { get; init; }
}

/// <param name="EntitledMinutes">This year's paid leave (8 hours a day).</param>
/// <param name="PendingMinutes">Asked for and not yet decided.</param>
public record LeaveBalanceDto(int Year, int EntitledMinutes, int UsedMinutes, int PendingMinutes)
{
    public int LeftMinutes => Math.Max(0, EntitledMinutes - UsedMinutes);
}

/// <summary>A shift of the current branch that is short of people of the person's department.</summary>
public record OpenShiftDto(
    DateOnly Date, Guid ShiftTemplateId, string ShiftName, TimeOnly StartTime, TimeOnly EndTime, Department Department, int Missing,
    bool Claimed);

public record ColleagueShiftDto(Guid AssignmentId, DateOnly Date, string ShiftName, TimeOnly StartTime, TimeOnly EndTime);
public record ColleagueDto(Guid UserId, string FullName, List<ColleagueShiftDto> Shifts);

public record MyRequestsDto(
    List<ClaimDto> Claims, List<SwapDto> SwapsOut, List<SwapDto> SwapsIn, List<LeaveDto> Leaves, LeaveBalanceDto LeaveBalance,
    List<AvailabilityDto> Availability);

public record PendingRequestsDto(List<ClaimDto> Claims, List<SwapDto> Swaps, List<LeaveDto> Leaves);
