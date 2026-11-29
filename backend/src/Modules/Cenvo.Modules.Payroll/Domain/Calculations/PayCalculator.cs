namespace Cenvo.Modules.Payroll.Domain.Calculations;

/// <summary>What one person's month is paid from.</summary>
public record PayInput
{
    public required int DaysInMonth { get; init; }
    public required decimal MonthlySalary { get; init; }
    public required decimal Allowance { get; init; }
    public required decimal OvertimeHourlyRate { get; init; }
    /// <summary>Work days + Σ holiday multipliers of holidays worked + holidays off (see the timesheet).</summary>
    public required decimal PaidDays { get; init; }
    public required int OvertimeMinutes { get; init; }
    /// <summary>Holiday overtime minutes, each already multiplied by its holiday's multiplier.</summary>
    public required decimal HolidayOvertimeWeightedMinutes { get; init; }
    public required decimal Commission { get; init; }
    /// <summary>Commission paid in an earlier month whose ticket was cancelled afterwards (positive number).</summary>
    public required decimal CommissionReversal { get; init; }
    public required decimal Bonus { get; init; }
    public required decimal Penalty { get; init; }
    public required decimal Advance { get; init; }
}

/// <summary>Every amount is whole VND. Net pay can be negative (an advance larger than the month's pay).</summary>
public record PayFigures(
    decimal BasePay, decimal AllowancePay, decimal OvertimePay, decimal Commission, decimal CommissionReversal,
    decimal Bonus, decimal Penalty, decimal Advance, decimal NetPay)
{
    /// <summary>Earnings before the advance is taken off.</summary>
    public decimal GrossPay => NetPay + Advance;
}

/// <summary>
/// Monthly pay. Salary and allowance are pro-rated by paid days over the real length of the month (28–31);
/// overtime is paid per approved hour. No insurance or income tax: net = gross − advance.
/// </summary>
public static class PayCalculator
{
    public static PayFigures Calculate(PayInput i)
    {
        if (i.DaysInMonth is < 28 or > 31) throw new ArgumentOutOfRangeException(nameof(i), "A month has 28–31 days.");
        var basePay = Vnd(i.MonthlySalary * i.PaidDays / i.DaysInMonth);
        var allowancePay = Vnd(i.Allowance * i.PaidDays / i.DaysInMonth);
        var overtimePay = Vnd(i.OvertimeHourlyRate * (i.OvertimeMinutes + i.HolidayOvertimeWeightedMinutes) / 60m);
        var commission = Vnd(i.Commission);
        var reversal = Vnd(i.CommissionReversal);
        var bonus = Vnd(i.Bonus);
        var penalty = Vnd(i.Penalty);
        var advance = Vnd(i.Advance);
        var net = basePay + allowancePay + overtimePay + commission - reversal + bonus - penalty - advance;
        return new PayFigures(basePay, allowancePay, overtimePay, commission, reversal, bonus, penalty, advance, net);
    }

    private static decimal Vnd(decimal amount) => Math.Round(amount, 0, MidpointRounding.AwayFromZero);
}
