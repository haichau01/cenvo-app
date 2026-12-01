using Cenvo.Modules.Cafe.Contracts;
using Cenvo.Modules.Storefront.Contracts;

namespace Cenvo.Modules.Storefront.Application.Orders;

/// <summary>
/// Cashier side of online orders. Confirming creates the café order (kitchen, and payment for a transfer) in the
/// same transaction as the status change, so an order is never confirmed without its café order or the reverse.
/// </summary>
public class OnlineOrderService(
    AppDbContext db, ICafeOrderIntake cafe, ICashierShifts shifts, IKitchenNotifier kitchen, IOnlineOrderNotifier notifier,
    ICurrentUser user)
{
    private const string OnlineLabel = "Online";

    /// <summary>
    /// Accepts the order; for a transfer order this is also "Đã nhận tiền" and records the payment in the cashier's shift.
    /// A table request joins the table's open bill instead.
    /// </summary>
    public async Task Confirm(Guid id, CancellationToken ct)
    {
        var order = await Load(id, ct);
        if (!order.AwaitsCashier) throw new BusinessException(StorefrontErrors.NotAwaitingAction);
        var created = order.IsTableOrder
            ? await cafe.AddToTable(order.BranchId, order.TableId!.Value, IntakeLines(order), ct)
            : await TakeAway(order, ct);
        order.Confirm(created.OrderId, created.Code, user.FullName, DateTime.UtcNow);
        await Save(order, ct);
        await kitchen.OrdersChanged(order.BranchId, ct);
    }

    private async Task<IntakeResult> TakeAway(OnlineOrder order, CancellationToken ct)
    {
        var shiftId = order.Payment == OnlineOrderPayment.Transfer
            ? await shifts.CurrentShiftId(ct) ?? throw new BusinessException(StorefrontErrors.ShiftNotOpen)
            : (Guid?)null;

        var created = await cafe.TakeAway(order.BranchId, ToIntake(order, shiftId), ct);
        if (shiftId != null && created.Total != order.Total) throw new BusinessException(StorefrontErrors.AmountMismatch);
        return created;
    }

    public async Task Reject(Guid id, RejectOnlineOrderInput input, CancellationToken ct)
    {
        var order = await Load(id, ct);
        order.Reject(input.Reason, input.MoneyReceived, user.FullName, DateTime.UtcNow);
        await Save(order, ct);
    }

    /// <summary>The money of a turned-down transfer order went back to the customer.</summary>
    public async Task MarkRefunded(Guid id, CancellationToken ct)
    {
        var order = await Load(id, ct);
        order.MarkRefunded(user.FullName, DateTime.UtcNow);
        await Save(order, ct);
    }

    private static IntakeRequest ToIntake(OnlineOrder order, Guid? paidInShiftId)
    {
        var note = string.Join(" · ", new[] { $"{order.Code}", order.CustomerPhone, order.Note }.Where(s => !string.IsNullOrWhiteSpace(s)));
        return new IntakeRequest($"{OnlineLabel} · {order.CustomerName}", note, IntakeLines(order), paidInShiftId, order.Code);
    }

    private static List<IntakeLine> IntakeLines(OnlineOrder order) =>
        order.Lines.Select(l => new IntakeLine(l.ProductId, l.Name, l.UnitPrice, l.Quantity, l.Note,
            l.Toppings.Select(t => new IntakeTopping(t.ProductId, t.Name, t.UnitPrice, t.Quantity)).ToList())).ToList();

    private async Task<OnlineOrder> Load(Guid id, CancellationToken ct) =>
        await db.Set<OnlineOrder>().Include(o => o.Lines).ThenInclude(l => l.Toppings).FirstOrDefaultAsync(o => o.Id == id, ct)
        ?? throw new NotFoundException("đơn online", id);

    private async Task Save(OnlineOrder order, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessException(StorefrontErrors.NotAwaitingAction); // another cashier handled it first
        }
        await notifier.OnlineOrdersChanged(order.BranchId, ct);
    }
}
