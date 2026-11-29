namespace Cenvo.Modules.Payroll.Application.Payrolls;

public record LockInput(DateOnly Month);
public record CancelPayrollInput(string? Reason);

public record PayslipEntryDto(PayslipEntryKind Kind, DateOnly Date, string Description, string? RecordedByName, decimal Amount);

/// <summary>A payslip of a draft (with warnings, not stored) or of a locked payroll (snapshot).</summary>
public record PayslipDto
{
    /// <summary>Null on a draft (nothing is stored yet).</summary>
    public required Guid? Id { get; init; }
    public required Guid EmployeeId { get; init; }
    public required string EmployeeName { get; init; }
    public required Department? Department { get; init; }
    public required string? Position { get; init; }
    public required decimal MonthlySalary { get; init; }
    public required decimal Allowance { get; init; }
    public required decimal OvertimeHourlyRate { get; init; }
    public required int DaysInMonth { get; init; }
    public required decimal PaidDays { get; init; }
    public required int WorkDays { get; init; }
    public required int HolidaysWorked { get; init; }
    public required int HolidaysOff { get; init; }
    public required int PaidLeaveDays { get; init; }
    public required int UnpaidLeaveShifts { get; init; }
    public required int AbsentShifts { get; init; }
    public required int LateCount { get; init; }
    public required int OvertimeMinutes { get; init; }
    public required int HolidayOvertimeMinutes { get; init; }
    public required int CommissionTickets { get; init; }
    public required decimal BasePay { get; init; }
    public required decimal AllowancePay { get; init; }
    public required decimal OvertimePay { get; init; }
    public required decimal Commission { get; init; }
    public required decimal CommissionReversal { get; init; }
    public required decimal Bonus { get; init; }
    public required decimal Penalty { get; init; }
    public required decimal Advance { get; init; }
    public required decimal NetPay { get; init; }
    public required DateTime? PaidAt { get; init; }
    public required string? PaidByName { get; init; }
    public required List<PayslipEntryDto> Entries { get; init; }
    /// <summary>Things to check before locking (draft only).</summary>
    public required string[] Warnings { get; init; }

    public static PayslipDto From(Payslip s, bool stored, string[] warnings) => new()
    {
        Id = stored ? s.Id : null, EmployeeId = s.EmployeeId, EmployeeName = s.EmployeeName, Department = s.Department,
        Position = s.Position, MonthlySalary = s.MonthlySalary, Allowance = s.Allowance, OvertimeHourlyRate = s.OvertimeHourlyRate,
        DaysInMonth = s.DaysInMonth, PaidDays = s.PaidDays, WorkDays = s.WorkDays, HolidaysWorked = s.HolidaysWorked,
        HolidaysOff = s.HolidaysOff, PaidLeaveDays = s.PaidLeaveDays, UnpaidLeaveShifts = s.UnpaidLeaveShifts, AbsentShifts = s.AbsentShifts, LateCount = s.LateCount, OvertimeMinutes = s.OvertimeMinutes,
        HolidayOvertimeMinutes = s.HolidayOvertimeMinutes, CommissionTickets = s.CommissionTickets, BasePay = s.BasePay,
        AllowancePay = s.AllowancePay, OvertimePay = s.OvertimePay, Commission = s.Commission,
        CommissionReversal = s.CommissionReversal, Bonus = s.Bonus, Penalty = s.Penalty, Advance = s.Advance, NetPay = s.NetPay,
        PaidAt = s.PaidAt, PaidByName = s.PaidByName,
        Entries = s.Entries.OrderBy(e => e.Date).ThenBy(e => e.Kind)
            .Select(e => new PayslipEntryDto(e.Kind, e.Date, e.Description, e.RecordedByName, e.Amount)).ToList(),
        Warnings = warnings,
    };
}

/// <summary>One month: the locked snapshot if there is one, else the live draft.</summary>
/// <param name="LockBlockedReason">Why the draft cannot be locked yet; null = it can.</param>
/// <param name="CanCancel">The locked payroll is the latest and nobody is paid yet.</param>
public record PayrollMonthDto(
    DateOnly Month, int DaysInMonth, bool IsLocked, Guid? PayrollId, DateTime? LockedAt, string? LockedByName,
    string? LockBlockedReason, bool CanCancel, decimal TotalNet, int PaidCount, List<PayslipDto> Payslips);

/// <remarks>Built in SQL → init properties.</remarks>
public record PayrollSummaryDto
{
    public required Guid Id { get; init; }
    public required DateOnly Month { get; init; }
    public required PayrollStatus Status { get; init; }
    public required DateTime LockedAt { get; init; }
    public required string LockedByName { get; init; }
    public required decimal TotalNet { get; init; }
    public required int PayslipCount { get; init; }
    public required int PaidCount { get; init; }
    public required string? CancelReason { get; init; }
}

public record MyPayslipDto(DateOnly Month, DateTime LockedAt, PayslipDto Payslip);
