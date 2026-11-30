using Cenvo.Modules.Reports.Application.Profit;

namespace Cenvo.Modules.Reports.Application.Dashboard;

/// <summary>What is happening right now in one branch.</summary>
public record LiveCounts
{
    public int OpenOrders { get; init; }
    public decimal OpenOrdersTotal { get; init; }
    public int CarsWaiting { get; init; }
    public int CarsWashing { get; init; }
    /// <summary>Washed, waiting for the customer to pick up.</summary>
    public int CarsReady { get; init; }
}

public record BranchToday(Guid BranchId, string BranchName, SalesFigures Today, SalesFigures Yesterday, LiveCounts Live);

/// <summary>One alert line: what it is and a short detail (quantity left, due date, amount owed).</summary>
public record AlertItem(string Title, string Detail);

/// <param name="Count">All items of this kind; <see cref="Items"/> holds the first few.</param>
public record AlertGroup(AlertKind Kind, int Count, List<AlertItem> Items);

public enum AlertKind { LowStock = 1, MaintenanceDue = 2, MembershipExpiring = 3, OverdueDebt = 4 }

/// <param name="Alerts">Only for one selected branch (null in the chain-wide view).</param>
public record DashboardDto(DateOnly Today, List<BranchToday> Branches, SalesFigures TodayTotal, SalesFigures YesterdayTotal,
    List<AlertGroup>? Alerts);
