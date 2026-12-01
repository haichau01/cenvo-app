namespace Cenvo.Modules.Storefront.Contracts;

/// <summary>Tells the branch's cashier screens that online orders changed (the Api implements it with SignalR).</summary>
public interface IOnlineOrderNotifier
{
    Task OnlineOrdersChanged(Guid branchId, CancellationToken ct = default);
}
