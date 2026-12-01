using Cenvo.Modules.Cafe.Contracts;

namespace Cenvo.Modules.Storefront.Application.Orders;

/// <summary>The cashier's inbox of online orders for the current branch.</summary>
public class OnlineOrderQueryService(AppDbContext db, ICafeOrderIntake cafe)
{
    public const int InboxSize = 100;

    /// <summary>Orders to act on, refunds still owed, and everything placed today; newest first.</summary>
    public async Task<List<OnlineOrderDto>> Inbox(CancellationToken ct)
    {
        var today = VnTime.StartOfDayUtc(VnTime.Today);
        var rows = await db.Set<OnlineOrder>().AsNoTracking()
            .Where(o => o.Status == OnlineOrderStatus.AwaitingTransfer || o.Status == OnlineOrderStatus.Pending
                        || (o.RefundDue && o.RefundedAt == null)
                        || o.PlacedAt >= today)
            .OrderByDescending(o => o.PlacedAt)
            .Take(InboxSize)
            .Select(o => new InboxRow
            {
                CafeOrderId = o.CafeOrderId,
                Order = new OnlineOrderDto
                {
                    Id = o.Id, Code = o.Code, Status = o.Status, Stage = OrderStage.AwaitingConfirmation, Payment = o.Payment,
                    CustomerName = o.CustomerName, CustomerPhone = o.CustomerPhone, Channel = o.Channel, TableName = o.TableName,
                    Note = o.Note, Total = o.Total, PlacedAt = o.PlacedAt,
                    Lines = o.Lines.AsQueryable().Select(OrderProjections.Line).ToArray(),
                    CafeOrderCode = o.CafeOrderCode, ConfirmedByName = o.ConfirmedByName, RejectReason = o.RejectReason,
                    RefundDue = o.RefundDue, RefundedAt = o.RefundedAt, RefundedByName = o.RefundedByName,
                },
            })
            .ToListAsync(ct);

        var cafeIds = rows.Where(r => r.CafeOrderId != null).Select(r => r.CafeOrderId!.Value).ToList();
        var progress = await cafe.Progress(cafeIds, ct);
        return rows.Select(r => r.Order with
        {
            Stage = OrderStages.Of(r.Order.Status, r.CafeOrderId is { } id ? progress.GetValueOrDefault(id) : null),
        }).ToList();
    }

    private class InboxRow
    {
        public Guid? CafeOrderId { get; init; }
        public required OnlineOrderDto Order { get; init; }
    }
}
