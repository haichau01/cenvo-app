using Cenvo.Modules.Cafe.Contracts;
using Cenvo.Modules.Storefront.Application.Orders;

namespace Cenvo.Modules.Storefront.Integration;

/// <summary>
/// The table's QR changed because its guests paid (or a manager replaced it): requests still waiting under the old QR
/// are turned down, so a cashier cannot approve them onto the next guests' bill.
/// </summary>
public class TableQrRotatedHandler(AppDbContext db) : IDomainEventHandler<TableQrRotated>
{
    public async Task Handle(TableQrRotated e, CancellationToken ct)
    {
        var waiting = await db.Set<OnlineOrder>().AwaitingCashier().Where(o => o.TableId == e.TableId).ToListAsync(ct);
        var now = DateTime.UtcNow;
        foreach (var order in waiting) order.TurnDownAfterTablePaid(now);
    }
}
