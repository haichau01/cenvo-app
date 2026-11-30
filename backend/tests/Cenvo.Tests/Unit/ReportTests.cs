using Cenvo.Modules.Reports.Application.Profit;
using Cenvo.Modules.Reports.Domain.Calculations;
using Cenvo.SharedKernel;

namespace Cenvo.Tests.Unit;

public class ReportTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid();

    [Fact]
    public void Payroll_is_split_by_worked_minutes_and_adds_up_exactly()
    {
        var shares = PayrollSplit.Split(10_000_000, new Dictionary<Guid, int> { [A] = 100, [B] = 200 }, [A, B, C]);

        Assert.Equal(3_333_333, shares[A]);
        Assert.Equal(6_666_667, shares[B]); // the largest share takes the rounding
        Assert.False(shares.ContainsKey(C)); // assigned but never worked there
        Assert.Equal(10_000_000, shares.Values.Sum());
    }

    [Fact]
    public void Payroll_without_worked_minutes_is_split_evenly_over_assigned_branches()
    {
        var shares = PayrollSplit.Split(1_000_000, new Dictionary<Guid, int>(), [A, B, C]);

        Assert.Equal(3, shares.Count);
        Assert.Equal(1_000_000, shares.Values.Sum());
        Assert.All(shares.Values, v => Assert.InRange(v, 333_333, 333_334));
    }

    [Fact]
    public void Payroll_with_no_branch_at_all_stays_unallocated()
    {
        Assert.Empty(PayrollSplit.Split(5_000_000, new Dictionary<Guid, int>(), []));
        Assert.Empty(PayrollSplit.Split(0, new Dictionary<Guid, int> { [A] = 60 }, [A]));
    }

    [Fact]
    public void Months_lists_first_days_and_limits_the_span()
    {
        var months = ReportPeriod.Months(new DateOnly(2026, 11, 15), new DateOnly(2027, 2, 3));

        Assert.Equal([new(2026, 11, 1), new(2026, 12, 1), new(2027, 1, 1), new(2027, 2, 1)], months);
        Assert.Throws<BusinessException>(() => ReportPeriod.Months(new DateOnly(2026, 5, 1), new DateOnly(2026, 4, 1)));
        Assert.Throws<BusinessException>(() => ReportPeriod.Months(new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1)));
    }

    [Fact]
    public void Net_profit_is_gross_profit_minus_expenses_plus_other_income()
    {
        var sales = new SalesFigures
        {
            CafeRevenue = 1_000_000, CafeCost = 300_000,
            WashRevenue = 500_000, MembershipRevenue = 200_000, WashSupplies = 50_000, Commission = 100_000,
            RetailRevenue = 800_000, RetailCost = 600_000,
        };
        var line = new ProfitLine(sales, Payroll: 400_000, EquipmentWork: 70_000, Depreciation: 30_000, StockLoss: 20_000,
            OtherExpense: 10_000, OtherIncome: 5_000);

        Assert.Equal(2_500_000, sales.Revenue);
        Assert.Equal(1_450_000, sales.GrossProfit); // 700k café + 550k wash + 200k appliances
        Assert.Equal(530_000, line.Expenses);
        Assert.Equal(925_000, line.NetProfit);
        Assert.Equal(1_850_000, (line + line).NetProfit);
    }
}
