using System.ComponentModel.DataAnnotations;

namespace Cenvo.Modules.Payroll.Domain;

/// <summary>Who is paid and from what: the pay terms and the month's work, as known when the payroll is worked out.</summary>
public record PayslipSource
{
    public required Guid EmployeeId { get; init; }
    public required string EmployeeName { get; init; }
    public required Department? Department { get; init; }
    public required string? Position { get; init; }
    public required int DaysInMonth { get; init; }
    public required decimal MonthlySalary { get; init; }
    public required decimal Allowance { get; init; }
    public required decimal OvertimeHourlyRate { get; init; }
    /// <summary>Null = no punches or shifts this month.</summary>
    public required TimesheetTotals? Timesheet { get; init; }
    public required int CommissionTickets { get; init; }
    public required decimal Commission { get; init; }
    public required IReadOnlyCollection<PayslipEntry> Entries { get; init; }
}

/// <summary>One person's pay for one month. Worked out live for a draft, stored (snapshot) once the payroll is locked.</summary>
public class Payslip
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PayrollId { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeName { get; set; } = "";
    public Department? Department { get; set; }
    public string? Position { get; set; }

    public decimal MonthlySalary { get; set; }
    public decimal Allowance { get; set; }
    public decimal OvertimeHourlyRate { get; set; }

    public int DaysInMonth { get; set; }
    [Precision(18, 3)] public decimal PaidDays { get; set; }
    public int WorkDays { get; set; }
    public int HolidaysWorked { get; set; }
    public int HolidaysOff { get; set; }
    public int PaidLeaveDays { get; set; }
    public int UnpaidLeaveShifts { get; set; }
    public int AbsentShifts { get; set; }
    public int LateCount { get; set; }
    public int OvertimeMinutes { get; set; }
    public int HolidayOvertimeMinutes { get; set; }
    public int CommissionTickets { get; set; }

    public decimal BasePay { get; set; }
    public decimal AllowancePay { get; set; }
    public decimal OvertimePay { get; set; }
    public decimal Commission { get; set; }
    public decimal CommissionReversal { get; set; }
    public decimal Bonus { get; set; }
    public decimal Penalty { get; set; }
    public decimal Advance { get; set; }
    public decimal NetPay { get; set; }

    public DateTime? PaidAt { get; set; }
    public string? PaidByName { get; set; }
    public List<PayslipEntry> Entries { get; set; } = [];

    public bool IsPaid => PaidAt != null;

    /// <summary>A payslip with nothing on it (no salary rate, no work, no money) is left out of the payroll.</summary>
    public bool IsEmpty => MonthlySalary == 0 && Allowance == 0 && NetPay == 0 && Advance == 0 && Entries.Count == 0
                           && CommissionTickets == 0 && PaidDays == 0;

    public static Payslip Create(PayslipSource s)
    {
        var t = s.Timesheet;
        var figures = PayCalculator.Calculate(new PayInput
        {
            DaysInMonth = s.DaysInMonth,
            MonthlySalary = s.MonthlySalary,
            Allowance = s.Allowance,
            OvertimeHourlyRate = s.OvertimeHourlyRate,
            PaidDays = t?.PaidDays ?? 0,
            OvertimeMinutes = t?.OvertimeMinutes ?? 0,
            HolidayOvertimeWeightedMinutes = t?.HolidayOvertimeWeightedMinutes ?? 0,
            Commission = s.Commission,
            CommissionReversal = Sum(s.Entries, PayslipEntryKind.CommissionReversal),
            Bonus = Sum(s.Entries, PayslipEntryKind.Bonus),
            Penalty = Sum(s.Entries, PayslipEntryKind.Penalty),
            Advance = Sum(s.Entries, PayslipEntryKind.Advance),
        });
        var slip = new Payslip
        {
            EmployeeId = s.EmployeeId, EmployeeName = s.EmployeeName, Department = s.Department, Position = s.Position,
            MonthlySalary = s.MonthlySalary, Allowance = s.Allowance, OvertimeHourlyRate = s.OvertimeHourlyRate,
            DaysInMonth = s.DaysInMonth, PaidDays = t?.PaidDays ?? 0, WorkDays = t?.WorkDays ?? 0,
            HolidaysWorked = t?.HolidaysWorked ?? 0, HolidaysOff = t?.HolidaysOff ?? 0,
            PaidLeaveDays = t?.PaidLeaveDays ?? 0, UnpaidLeaveShifts = t?.UnpaidLeaveShifts ?? 0, AbsentShifts = t?.AbsentShifts ?? 0,
            LateCount = t?.LateCount ?? 0, OvertimeMinutes = t?.OvertimeMinutes ?? 0, HolidayOvertimeMinutes = t?.HolidayOvertimeMinutes ?? 0,
            CommissionTickets = s.CommissionTickets,
            BasePay = figures.BasePay, AllowancePay = figures.AllowancePay, OvertimePay = figures.OvertimePay,
            Commission = figures.Commission, CommissionReversal = figures.CommissionReversal, Bonus = figures.Bonus,
            Penalty = figures.Penalty, Advance = figures.Advance, NetPay = figures.NetPay,
        };
        foreach (var entry in s.Entries)
        {
            entry.PayslipId = slip.Id;
            slip.Entries.Add(entry);
        }
        return slip;
    }

    internal void MarkPaid(string byName, DateTime now)
    {
        if (IsPaid) throw new BusinessException(PayrollErrors.AlreadyPaid);
        PaidAt = now;
        PaidByName = byName;
    }

    private static decimal Sum(IEnumerable<PayslipEntry> entries, PayslipEntryKind kind) =>
        entries.Where(e => e.Kind == kind).Sum(e => e.Amount);
}
