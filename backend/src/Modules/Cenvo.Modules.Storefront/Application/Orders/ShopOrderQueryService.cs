using Cenvo.Modules.Cafe.Contracts;

namespace Cenvo.Modules.Storefront.Application.Orders;

/// <summary>The customer's view of one order, found by the secret token in their link (runs as a visitor of the branch).</summary>
public class ShopOrderQueryService(AppDbContext db, ICafeOrderIntake cafe, IPaymentAccount account)
{
    public async Task<ShopOrderDto> Track(string trackingToken, CancellationToken ct)
    {
        var row = await db.Set<OnlineOrder>().AsNoTracking()
            .Where(o => o.TrackingToken == trackingToken)
            .Select(o => new TrackRow
            {
                Status = o.Status,
                CafeOrderId = o.CafeOrderId,
                Order = new ShopOrderDto
                {
                    Code = o.Code, Stage = OrderStage.AwaitingConfirmation, PlacedAt = o.PlacedAt, CustomerName = o.CustomerName,
                    TableName = o.TableName,
                    Payment = o.Payment, Total = o.Total, Lines = o.Lines.AsQueryable().Select(OrderProjections.Line).ToArray(),
                    RejectReason = o.RejectReason, RefundDue = o.RefundDue, Refunded = o.RefundedAt != null,
                    CanCancel = o.Status == OnlineOrderStatus.Pending,
                },
            })
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException("đơn", trackingToken);

        var progress = row.CafeOrderId is { } id ? (await cafe.Progress([id], ct)).GetValueOrDefault(id) : (CafeOrderProgress?)null;
        var transfer = row.Status == OnlineOrderStatus.AwaitingTransfer ? await Transfer(row.Order, ct) : null;
        return row.Order with { Stage = OrderStages.Of(row.Status, progress), Transfer = transfer };
    }

    /// <summary>What the guest sees on scanning: which table they are at, nothing of its bill. A replaced QR is refused.</summary>
    public async Task<TableInfoDto> Table(string qrToken, CancellationToken ct) =>
        new((await cafe.TableByQr(qrToken, ct) ?? throw new BusinessException(StorefrontErrors.TableQrExpired)).Name);

    private async Task<TransferDto?> Transfer(ShopOrderDto order, CancellationToken ct)
    {
        var bank = await account.Current(ct);
        if (bank == null) return null; // the owner removed the account after the order was placed: the shop will call
        var content = VietQr.TransferContent(order.Code);
        return new TransferDto(bank.BankName, bank.Number, bank.HolderName, order.Total, content,
            VietQr.Payload(bank.Bin, bank.Number, order.Total, content));
    }

    private class TrackRow
    {
        public OnlineOrderStatus Status { get; init; }
        public Guid? CafeOrderId { get; init; }
        public required ShopOrderDto Order { get; init; }
    }
}
