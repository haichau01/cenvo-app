namespace Cenvo.Modules.Reports.Application.Profit;

/// <summary>
/// Sales of the three businesses over some period, with their direct costs. Same rules as the per-business reports:
/// café and wash count by payment time; appliances by issue time minus returns by return time.
/// </summary>
public record SalesFigures
{
    public static readonly SalesFigures Zero = new();

    public int CafeOrders { get; init; }
    public decimal CafeRevenue { get; init; }
    /// <summary>Ingredients issued for the orders (posted sale issues).</summary>
    public decimal CafeCost { get; init; }

    public int WashTickets { get; init; }
    public decimal WashRevenue { get; init; }
    /// <summary>Wash packages sold (money taken now; the washes they cover later earn nothing).</summary>
    public decimal MembershipRevenue { get; init; }
    public decimal WashSupplies { get; init; }
    public decimal Commission { get; init; }

    public int RetailInvoices { get; init; }
    /// <summary>Invoices issued − goods returned.</summary>
    public decimal RetailRevenue { get; init; }
    /// <summary>Cost of goods issued − cost of goods returned.</summary>
    public decimal RetailCost { get; init; }

    public decimal CafeGross => CafeRevenue - CafeCost;
    public decimal WashGross => WashRevenue + MembershipRevenue - WashSupplies - Commission;
    public decimal RetailGross => RetailRevenue - RetailCost;
    public decimal Revenue => CafeRevenue + WashRevenue + MembershipRevenue + RetailRevenue;
    public decimal GrossProfit => CafeGross + WashGross + RetailGross;

    public static SalesFigures operator +(SalesFigures a, SalesFigures b) => new()
    {
        CafeOrders = a.CafeOrders + b.CafeOrders,
        CafeRevenue = a.CafeRevenue + b.CafeRevenue,
        CafeCost = a.CafeCost + b.CafeCost,
        WashTickets = a.WashTickets + b.WashTickets,
        WashRevenue = a.WashRevenue + b.WashRevenue,
        MembershipRevenue = a.MembershipRevenue + b.MembershipRevenue,
        WashSupplies = a.WashSupplies + b.WashSupplies,
        Commission = a.Commission + b.Commission,
        RetailInvoices = a.RetailInvoices + b.RetailInvoices,
        RetailRevenue = a.RetailRevenue + b.RetailRevenue,
        RetailCost = a.RetailCost + b.RetailCost,
    };

    public static SalesFigures Sum(IEnumerable<SalesFigures> items) => items.Aggregate(Zero, (total, x) => total + x);
}

/// <summary>Sales of one branch on one Vietnam day.</summary>
public record BranchDaySales(Guid BranchId, DateOnly Date, SalesFigures Figures);
