using Cenvo.Modules.Storefront.Application.Orders;

namespace Cenvo.Api.Endpoints;

/// <summary>Cashier inbox of online orders (current branch only, through the branch filter).</summary>
public static class OnlineOrderEndpoints
{
    public static void MapOnlineOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var orders = app.MapGroup("/api/online-orders").WithTags("Đơn online").RequireAuthorization(Policies.Cashiers);
        orders.MapGet("/", (OnlineOrderQueryService svc, CancellationToken ct) => svc.Inbox(ct));
        orders.MapPost("/{id:guid}/confirm", (Guid id, OnlineOrderService svc, CancellationToken ct) => svc.Confirm(id, ct));
        orders.MapPost("/{id:guid}/reject", (Guid id, RejectOnlineOrderInput i, OnlineOrderService svc, CancellationToken ct) =>
            svc.Reject(id, i, ct));
        // The money sits in the chain's bank account, which cashiers do not operate: only a manager can say it went back.
        orders.MapPost("/{id:guid}/refunded", (Guid id, OnlineOrderService svc, CancellationToken ct) => svc.MarkRefunded(id, ct))
            .RequireAuthorization(Policies.Managers);
    }
}
