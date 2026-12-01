using Cenvo.Modules.Cafe.Application.Orders;

namespace Cenvo.Modules.Cafe.Integration;

/// <summary>The guests of a table paid → its QR changes once no other bill is open there.</summary>
public class TableQrRotationHandler(AppDbContext db) : IDomainEventHandler<CafeOrderPaid>
{
    public async Task Handle(CafeOrderPaid e, CancellationToken ct)
    {
        var tableId = (await db.Set<CafeOrder>().FindAsync([e.OrderId], ct))?.TableId;
        await db.RotateQrIfVacated(tableId, e.OrderId, ct);
    }
}
