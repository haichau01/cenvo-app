using Cenvo.Modules.Attendance.Domain.Calculations;
using Cenvo.Modules.Hr.Domain;
using Cenvo.Modules.Payroll.Application.Payrolls;
using Cenvo.Modules.Payroll.Domain;
using Cenvo.Modules.Payroll.Domain.Calculations;
using Cenvo.SharedKernel;

namespace Cenvo.Tests.Unit;

public class PayCalculatorTests
{
    private static PayInput Input(decimal paidDays, int days = 30) => new()
    {
        DaysInMonth = days, MonthlySalary = 6_000_000, Allowance = 600_000, OvertimeHourlyRate = 30_000,
        PaidDays = paidDays, OvertimeMinutes = 0, HolidayOvertimeWeightedMinutes = 0,
        Commission = 0, CommissionReversal = 0, Bonus = 0, Penalty = 0, Advance = 0,
    };

    [Fact]
    public void Salary_and_allowance_are_pro_rated_by_paid_days_over_the_real_month_length()
    {
        var full = PayCalculator.Calculate(Input(paidDays: 31, days: 31));
        Assert.Equal(6_000_000, full.BasePay);
        Assert.Equal(600_000, full.AllowancePay);

        var february = PayCalculator.Calculate(Input(paidDays: 20, days: 28));
        Assert.Equal(4_285_714, february.BasePay); // 6,000,000 × 20 / 28 = 4,285,714.28…
        Assert.Equal(428_571, february.AllowancePay);
    }

    [Fact]
    public void Holiday_multiplier_can_take_pay_above_the_monthly_salary()
    {
        var figures = PayCalculator.Calculate(Input(paidDays: 32)); // 30 days, one holiday worked at ×3
        Assert.Equal(6_400_000, figures.BasePay);
    }

    [Fact]
    public void Overtime_is_paid_per_approved_hour_and_holiday_minutes_come_weighted()
    {
        var figures = PayCalculator.Calculate(Input(0) with { OvertimeMinutes = 90, HolidayOvertimeWeightedMinutes = 60 * 3 });
        Assert.Equal(30_000 * 1.5m + 30_000 * 3, figures.OvertimePay);
    }

    [Fact]
    public void Net_pay_adds_commission_and_bonus_and_takes_off_reversal_penalty_and_advance()
    {
        var figures = PayCalculator.Calculate(Input(paidDays: 30) with
        {
            Commission = 850_500.4m, CommissionReversal = 20_000, Bonus = 200_000, Penalty = 50_000, Advance = 1_000_000,
        });
        Assert.Equal(850_500, figures.Commission);
        Assert.Equal(6_000_000 + 600_000 + 850_500 - 20_000 + 200_000 - 50_000 - 1_000_000, figures.NetPay);
        Assert.Equal(figures.NetPay + 1_000_000, figures.GrossPay);
    }

    [Fact]
    public void An_advance_larger_than_the_pay_gives_negative_net_pay()
    {
        var figures = PayCalculator.Calculate(Input(paidDays: 1) with { Advance = 3_000_000 });
        Assert.True(figures.NetPay < 0);
    }

    [Fact]
    public void Payslip_entry_kinds_share_the_numbers_of_hr_adjustment_kinds()
    {
        Assert.Equal((int)AdjustmentKind.Advance, (int)PayslipEntryKind.Advance);
        Assert.Equal((int)AdjustmentKind.Bonus, (int)PayslipEntryKind.Bonus);
        Assert.Equal((int)AdjustmentKind.Penalty, (int)PayslipEntryKind.Penalty);
        Assert.Equal(Enum.GetValues<AdjustmentKind>().Length, Enum.GetValues<PayslipEntryKind>().Length - 1);
    }
}

public class PayrollLockTests
{
    private static readonly DateOnly October = new(2026, 10, 1);
    private static readonly DateOnly Today = new(2026, 11, 3);

    private static Payslip Slip(string name, decimal salary = 6_000_000, PayslipEntry[]? entries = null) => Payslip.Create(new PayslipSource
    {
        EmployeeId = Guid.NewGuid(), EmployeeName = name, Department = Department.Cafe, Position = "Pha chế", DaysInMonth = 31,
        MonthlySalary = salary, Allowance = 0, OvertimeHourlyRate = 0,
        Timesheet = new TimesheetTotals { WorkDays = 31, PaidDays = 31 },
        CommissionTickets = 0, Commission = 0, Entries = entries ?? [],
    });

    [Fact]
    public void A_month_is_locked_only_after_it_ends_and_in_order()
    {
        Assert.Null(MonthlyPayroll.LockBlocker(October, latestLocked: null, Today)); // the first payroll ever
        Assert.Null(MonthlyPayroll.LockBlocker(October, new DateOnly(2026, 9, 1), Today));
        Assert.Equal(PayrollErrors.MonthNotOver, MonthlyPayroll.LockBlocker(new DateOnly(2026, 11, 1), October, Today));
        Assert.Equal(PayrollErrors.AlreadyLocked, MonthlyPayroll.LockBlocker(October, October, Today));
        Assert.Equal(PayrollErrors.LaterMonthLocked, MonthlyPayroll.LockBlocker(new DateOnly(2026, 9, 1), October, Today));
        Assert.Equal(PayrollErrors.PreviousNotLocked(new DateOnly(2026, 9, 1)),
            MonthlyPayroll.LockBlocker(October, new DateOnly(2026, 8, 1), Today));
        Assert.Null(MonthlyPayroll.LockBlocker(October, null, new DateOnly(2026, 11, 1))); // the 1st: October is over
    }

    [Fact]
    public void Locking_snapshots_the_payslips_and_the_total()
    {
        var payroll = MonthlyPayroll.Lock(new DateOnly(2026, 10, 15), null, [Slip("An"), Slip("Bình", 3_100_000)], "Chủ", DateTime.UtcNow, Today);
        Assert.Equal(October, payroll.Month);
        Assert.Equal(9_100_000, payroll.TotalNet);
        Assert.All(payroll.Payslips, s => Assert.Equal(payroll.Id, s.PayrollId));
        Assert.Throws<BusinessException>(() => MonthlyPayroll.Lock(October, null, [], "Chủ", DateTime.UtcNow, Today));
    }

    [Fact]
    public void Paying_is_once_per_payslip_and_blocks_cancelling_the_lock()
    {
        var payroll = MonthlyPayroll.Lock(October, null, [Slip("An"), Slip("Bình")], "Chủ", DateTime.UtcNow, Today);
        var first = payroll.Payslips[0];
        payroll.Pay(first.Id, "Chủ", DateTime.UtcNow);
        Assert.Throws<BusinessException>(() => payroll.Pay(first.Id, "Chủ", DateTime.UtcNow));
        Assert.Equal(1, payroll.PayAll("Chủ", DateTime.UtcNow));
        Assert.Equal(2, payroll.PaidCount);

        var ex = Assert.Throws<BusinessException>(() => payroll.Cancel("Nhập sai", isLatest: true, "Chủ", DateTime.UtcNow));
        Assert.Equal(PayrollErrors.HasPaid, ex.Message);
    }

    [Fact]
    public void Only_the_latest_unpaid_lock_can_be_cancelled_with_a_reason()
    {
        var payroll = MonthlyPayroll.Lock(October, null, [Slip("An")], "Chủ", DateTime.UtcNow, Today);
        Assert.Throws<BusinessException>(() => payroll.Cancel(" ", isLatest: true, "Chủ", DateTime.UtcNow));
        Assert.Throws<BusinessException>(() => payroll.Cancel("Nhập sai", isLatest: false, "Chủ", DateTime.UtcNow));

        payroll.Cancel("Quên duyệt tăng ca", isLatest: true, "Chủ", DateTime.UtcNow);
        Assert.Equal(PayrollStatus.Cancelled, payroll.Status);
        Assert.Throws<BusinessException>(() => payroll.Pay(payroll.Payslips[0].Id, "Chủ", DateTime.UtcNow));
    }

    [Fact]
    public void Payslip_totals_its_entries_by_kind()
    {
        var slip = Slip("An", entries:
        [
            new PayslipEntry { Kind = PayslipEntryKind.Advance, Amount = 1_000_000, Description = "Ứng" },
            new PayslipEntry { Kind = PayslipEntryKind.Bonus, Amount = 300_000, Description = "Thưởng" },
            new PayslipEntry { Kind = PayslipEntryKind.CommissionReversal, Amount = 15_000, Description = "RX-01" },
        ]);
        Assert.Equal(1_000_000, slip.Advance);
        Assert.Equal(300_000, slip.Bonus);
        Assert.Equal(15_000, slip.CommissionReversal);
        Assert.Equal(6_000_000 - 1_000_000 + 300_000 - 15_000, slip.NetPay);
        Assert.All(slip.Entries, e => Assert.Equal(slip.Id, e.PayslipId));
    }

    [Fact]
    public void A_payslip_with_nothing_on_it_is_empty_and_draft_warns_about_open_work()
    {
        var empty = Payslip.Create(new PayslipSource
        {
            EmployeeId = Guid.NewGuid(), EmployeeName = "Chủ", Department = null, Position = null, DaysInMonth = 30,
            MonthlySalary = 0, Allowance = 0, OvertimeHourlyRate = 0, Timesheet = null, CommissionTickets = 0, Commission = 0, Entries = [],
        });
        Assert.True(empty.IsEmpty);

        var slip = Slip("An");
        var warnings = DraftWarnings.For(hasProfile: true, hasRate: true,
            new TimesheetTotals { PendingApprovals = 2, ForgottenCheckOuts = 1, UnreviewedOvertimeMinutes = 30 }, slip);
        Assert.Equal(3, warnings.Length);
        Assert.Contains(DraftWarnings.For(hasProfile: false, hasRate: false, null, slip), w => w.Contains("hồ sơ"));
    }
}
