using Cenvo.Modules.Equipment.Domain;
using Cenvo.Modules.Equipment.Domain.Calculations;
using Cenvo.SharedKernel;

namespace Cenvo.Tests.Unit;

public class DepreciationTests
{
    private static readonly DateOnly Bought = new(2026, 3, 20);

    [Fact]
    public void Purchase_month_counts_as_a_full_month()
    {
        var state = Depreciation.AsOf(12_000_000, 0, 12, Bought, null, new DateOnly(2026, 3, 31));
        Assert.Equal(1_000_000, state.Monthly);
        Assert.Equal(1, state.MonthsElapsed);
        Assert.Equal(11_000_000, state.BookValue);
    }

    [Fact]
    public void Nothing_is_depreciated_before_the_purchase()
    {
        var state = Depreciation.AsOf(12_000_000, 0, 12, Bought, null, new DateOnly(2026, 2, 28));
        Assert.Equal(0, state.Accumulated);
        Assert.Equal(12_000_000, state.BookValue);
    }

    [Fact]
    public void Book_value_stops_at_salvage_and_last_month_absorbs_rounding()
    {
        // 10,000,000 / 3 = 3,333,333.33 → 3,333,333 a month, the last month takes 3,333,334.
        var end = Depreciation.AsOf(11_000_000, 1_000_000, 3, Bought, null, new DateOnly(2027, 1, 1));
        Assert.Equal(3, end.MonthsElapsed);
        Assert.Equal(10_000_000, end.Accumulated);
        Assert.Equal(1_000_000, end.BookValue);
        Assert.Equal(3_333_334, Depreciation.ForMonth(11_000_000, 1_000_000, 3, Bought, null, 2026, 5));
        Assert.Equal(0, Depreciation.ForMonth(11_000_000, 1_000_000, 3, Bought, null, 2026, 6));
    }

    [Fact]
    public void Retired_asset_stops_depreciating_after_its_retirement_month()
    {
        var state = Depreciation.AsOf(12_000_000, 0, 12, Bought, new DateOnly(2026, 5, 2), new DateOnly(2026, 12, 31));
        Assert.Equal(3, state.MonthsElapsed);
        Assert.Equal(0, Depreciation.ForMonth(12_000_000, 0, 12, Bought, new DateOnly(2026, 5, 2), 2026, 6));
    }
}

public class MaintenanceScheduleTests
{
    private static readonly DateOnly Done = new(2026, 11, 1);

    [Fact]
    public void Day_interval_is_due_soon_within_seven_days_and_overdue_after()
    {
        Assert.Equal(MaintenanceDue.Ok, MaintenanceSchedule.Evaluate(30, null, Done, 0, new DateOnly(2026, 11, 23), 0).Status);
        Assert.Equal(MaintenanceDue.DueSoon, MaintenanceSchedule.Evaluate(30, null, Done, 0, new DateOnly(2026, 11, 24), 0).Status);
        Assert.Equal(MaintenanceDue.DueSoon, MaintenanceSchedule.Evaluate(30, null, Done, 0, new DateOnly(2026, 12, 1), 0).Status);
        var late = MaintenanceSchedule.Evaluate(30, null, Done, 0, new DateOnly(2026, 12, 2), 0);
        Assert.Equal(MaintenanceDue.Overdue, late.Status);
        Assert.Equal(-1, late.DaysLeft);
    }

    [Fact]
    public void Run_hour_interval_counts_from_the_baseline_reading()
    {
        // 500 h from a baseline of 100 h → due at 600 h; "soon" in the last 50 h.
        Assert.Equal(MaintenanceDue.Ok, MaintenanceSchedule.Evaluate(null, 500, Done, 100 * 60, Done, 549 * 60).Status);
        Assert.Equal(MaintenanceDue.DueSoon, MaintenanceSchedule.Evaluate(null, 500, Done, 100 * 60, Done, 550 * 60).Status);
        var late = MaintenanceSchedule.Evaluate(null, 500, Done, 100 * 60, Done, 601 * 60);
        Assert.Equal(MaintenanceDue.Overdue, late.Status);
        Assert.Equal(600 * 60, late.DueAtRunMinutes);
    }

    [Fact]
    public void Whichever_interval_comes_first_decides()
    {
        var state = MaintenanceSchedule.Evaluate(365, 500, Done, 0, new DateOnly(2026, 11, 10), 510 * 60);
        Assert.Equal(MaintenanceDue.Overdue, state.Status);
        Assert.True(state.DaysLeft > 300);
    }

    [Fact]
    public void Plan_needs_at_least_one_positive_interval()
    {
        var plan = new MaintenancePlan();
        Assert.Throws<BusinessException>(() => plan.Update("Thay dầu", null, null, true));
        Assert.Throws<BusinessException>(() => plan.Update("Thay dầu", 0, 500, true));
    }

    [Fact]
    public void Recording_an_older_maintenance_keeps_the_newer_baseline()
    {
        var plan = new MaintenancePlan { StartOn = Done };
        plan.Update("Thay dầu", 30, null, true);
        plan.MarkDone(new DateOnly(2026, 11, 20), 1000);
        plan.MarkDone(new DateOnly(2026, 11, 10), 500);
        Assert.Equal(new DateOnly(2026, 11, 20), plan.LastDoneOn);
        Assert.Equal(1000, plan.LastDoneRunMinutes);
    }
}
