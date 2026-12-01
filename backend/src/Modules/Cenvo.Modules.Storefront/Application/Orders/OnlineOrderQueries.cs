namespace Cenvo.Modules.Storefront.Application.Orders;

/// <summary>Named conditions on online orders.</summary>
public static class OnlineOrderQueries
{
    /// <summary>Waiting for a cashier to act: the transfer to be checked, or the order to be accepted.</summary>
    public static IQueryable<OnlineOrder> AwaitingCashier(this IQueryable<OnlineOrder> orders) =>
        orders.Where(o => o.Status == OnlineOrderStatus.AwaitingTransfer || o.Status == OnlineOrderStatus.Pending);
}
