using System.Security.Cryptography;
using Cenvo.Modules.CarWash.Domain.Calculations;
using Cenvo.Modules.Storefront.Application.Cafe;
using Cenvo.Modules.Storefront.Contracts;

namespace Cenvo.Modules.Storefront.Application.Orders;

/// <summary>
/// Customer side of online café orders. Runs as a visitor of one branch (see the shop endpoints), so every query
/// and every new row belongs to that branch. Prices always come from the server, never from the request.
/// </summary>
public class ShopOrderService(
    AppDbContext db, ShopCafeQueryService menu, IPaymentAccount account, IDocumentNumberGenerator numbers,
    IOnlineOrderNotifier notifier, ICurrentUser visitor)
{
    /// <summary>Orders a phone number may have waiting for the cashier at once (stops a prank flooding the inbox).</summary>
    public const int MaxOpenOrdersPerPhone = 3;

    public async Task<PlacedOrderDto> PlaceCafeOrder(PlaceCafeOrderInput input, CancellationToken ct)
    {
        // A missing id binds to Guid.Empty: refuse it, or every such request would get the first one's tracking token.
        if (input.ClientRequestId == Guid.Empty) throw new BusinessException(StorefrontErrors.InvalidRequest);
        var phone = PhoneNumber.Normalize(input.Phone) ?? throw new BusinessException(StorefrontErrors.PhoneRequired);
        var repeat = await db.Set<OnlineOrder>().AsNoTracking()
            .Where(o => o.ClientRequestId == input.ClientRequestId && o.CustomerPhone == phone)
            .Select(o => new PlacedOrderDto(o.Code, o.TrackingToken))
            .FirstOrDefaultAsync(ct);
        if (repeat != null) return repeat;

        if (input.Payment == OnlineOrderPayment.Transfer && await account.Current(ct) == null)
            throw new BusinessException(StorefrontErrors.TransferNotOffered);
        var open = await db.Set<OnlineOrder>().CountAsync(o => o.CustomerPhone == phone
            && (o.Status == OnlineOrderStatus.AwaitingTransfer || o.Status == OnlineOrderStatus.Pending), ct);
        if (open >= MaxOpenOrdersPerPhone) throw new BusinessException(StorefrontErrors.TooManyOpenOrders);

        var lines = await Price(input.Lines ?? [], ct);
        var branchId = visitor.BranchId!.Value;
        var now = DateTime.UtcNow;
        var code = await numbers.Next(branchId, OnlineOrder.CodePrefix, now, ct);
        var order = OnlineOrder.Place(code, NewTrackingToken(), input.ClientRequestId, input.CustomerName, phone, input.Note,
            input.Payment, lines, now);
        db.Add(order);
        await db.SaveChangesAsync(ct);
        await notifier.OnlineOrdersChanged(branchId, ct);
        return new PlacedOrderDto(order.Code, order.TrackingToken);
    }

    public async Task Cancel(string trackingToken, CancellationToken ct)
    {
        var order = await db.Set<OnlineOrder>().FirstOrDefaultAsync(o => o.TrackingToken == trackingToken, ct)
                    ?? throw new NotFoundException("đơn", trackingToken);
        order.CancelByCustomer(DateTime.UtcNow);
        await db.SaveChangesAsync(ct);
        await notifier.OnlineOrdersChanged(order.BranchId, ct);
    }

    /// <summary>Looks up each item and topping on the branch's online menu; anything hidden or missing is refused.</summary>
    private async Task<List<PricedLine>> Price(IReadOnlyList<PlaceLineInput> lines, CancellationToken ct)
    {
        var ids = lines.SelectMany(l => (l.Toppings ?? []).Select(t => t.ProductId).Append(l.ProductId)).Distinct().ToList();
        var items = await menu.Orderable(ids, ct);
        return lines.Select(line =>
        {
            var item = items.GetValueOrDefault(line.ProductId);
            if (item == null || item.IsTopping) throw new BusinessException(StorefrontErrors.ItemUnavailable);
            var toppings = (line.Toppings ?? []).Select(t =>
            {
                var topping = items.GetValueOrDefault(t.ProductId);
                if (topping is not { IsTopping: true }) throw new BusinessException(StorefrontErrors.ToppingUnavailable);
                return (topping.Item, t.Quantity);
            }).ToList();
            return new PricedLine(item.Item, line.Quantity, line.Note, toppings);
        }).ToList();
    }

    /// <summary>128 random bits, URL-safe: unguessable, so the link alone grants access to the order.</summary>
    private static string NewTrackingToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(16)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
