using System.Linq.Expressions;
using Cenvo.Modules.Cafe.Contracts;
using Cenvo.Modules.CarWash.Domain.Calculations;
using Cenvo.Modules.Storefront.Application.Cafe;
using Cenvo.Modules.Storefront.Contracts;

namespace Cenvo.Modules.Storefront.Application.Orders;

/// <summary>
/// Customer side of online café orders: pickup orders and table-QR requests. Runs as a visitor of one branch (see the
/// shop endpoints), so every query and every new row belongs to that branch. Prices always come from the server.
/// </summary>
public class ShopOrderService(
    AppDbContext db, ShopCafeQueryService menu, IPaymentAccount account, ICafeOrderIntake cafe, IDocumentNumberGenerator numbers,
    IOnlineOrderNotifier notifier, ICurrentUser visitor)
{
    /// <summary>Orders a phone number may have waiting for the cashier at once (stops a prank flooding the inbox).</summary>
    public const int MaxOpenOrdersPerPhone = 3;
    /// <summary>Requests one table may have waiting for approval at once.</summary>
    public const int MaxOpenRequestsPerTable = 5;

    public async Task<PlacedOrderDto> PlaceCafeOrder(PlaceCafeOrderInput input, CancellationToken ct)
    {
        EnsureRequestId(input.ClientRequestId);
        var phone = PhoneNumber.Normalize(input.Phone) ?? throw new BusinessException(StorefrontErrors.PhoneRequired);
        var repeat = await Repeat(o => o.ClientRequestId == input.ClientRequestId && o.CustomerPhone == phone, ct);
        if (repeat != null) return repeat;

        if (input.Payment == OnlineOrderPayment.Transfer && await account.Current(ct) == null)
            throw new BusinessException(StorefrontErrors.TransferNotOffered);
        if (await db.Set<OnlineOrder>().AwaitingCashier().CountAsync(o => o.CustomerPhone == phone, ct) >= MaxOpenOrdersPerPhone)
            throw new BusinessException(StorefrontErrors.TooManyOpenOrders);

        var lines = await Price(input.Lines ?? [], ct);
        var code = await NextCode(ct);
        return await Add(OnlineOrder.Place(code, SecureToken.New(), input.ClientRequestId, input.CustomerName, phone, input.Note,
            input.Payment, lines, DateTime.UtcNow), ct);
    }

    public async Task<PlacedOrderDto> PlaceTableOrder(string qrToken, PlaceTableOrderInput input, CancellationToken ct)
    {
        EnsureRequestId(input.ClientRequestId);
        var table = await TableOf(qrToken, ct);
        var repeat = await Repeat(o => o.ClientRequestId == input.ClientRequestId && o.TableId == table.TableId, ct);
        if (repeat != null) return repeat;

        if (await db.Set<OnlineOrder>().AwaitingCashier().CountAsync(o => o.TableId == table.TableId, ct) >= MaxOpenRequestsPerTable)
            throw new BusinessException(StorefrontErrors.TooManyTableRequests);

        var lines = await Price(input.Lines ?? [], ct);
        var code = await NextCode(ct);
        return await Add(OnlineOrder.PlaceAtTable(code, SecureToken.New(), input.ClientRequestId, table.TableId, table.Name,
            input.CustomerName, lines, DateTime.UtcNow), ct);
    }

    public async Task Cancel(string trackingToken, CancellationToken ct)
    {
        var order = await db.Set<OnlineOrder>().FirstOrDefaultAsync(o => o.TrackingToken == trackingToken, ct)
                    ?? throw new NotFoundException("đơn", trackingToken);
        order.CancelByCustomer(DateTime.UtcNow);
        await db.SaveChangesAsync(ct);
        await notifier.OnlineOrdersChanged(order.BranchId, ct);
    }

    /// <summary>A missing id binds to Guid.Empty: refuse it, or such requests would get each other's tracking token.</summary>
    private static void EnsureRequestId(Guid clientRequestId)
    {
        if (clientRequestId == Guid.Empty) throw new BusinessException(StorefrontErrors.InvalidRequest);
    }

    /// <summary>The same checkout sent again (double tap, retry) returns the order it already created.</summary>
    private Task<PlacedOrderDto?> Repeat(Expression<Func<OnlineOrder, bool>> sameCheckout, CancellationToken ct) =>
        db.Set<OnlineOrder>().AsNoTracking()
            .Where(sameCheckout)
            .Select(o => new PlacedOrderDto(o.Code, o.TrackingToken))
            .FirstOrDefaultAsync(ct);

    private async Task<TableRef> TableOf(string qrToken, CancellationToken ct) =>
        await cafe.TableByQr(qrToken, ct) ?? throw new BusinessException(StorefrontErrors.TableQrExpired);

    private Task<string> NextCode(CancellationToken ct) =>
        numbers.Next(visitor.BranchId!.Value, OnlineOrder.CodePrefix, DateTime.UtcNow, ct);

    private async Task<PlacedOrderDto> Add(OnlineOrder order, CancellationToken ct)
    {
        db.Add(order);
        await db.SaveChangesAsync(ct);
        await notifier.OnlineOrdersChanged(order.BranchId, ct);
        return new PlacedOrderDto(order.Code, order.TrackingToken);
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
}
