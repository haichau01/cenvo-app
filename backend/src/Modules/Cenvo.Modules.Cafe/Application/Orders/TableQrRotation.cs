namespace Cenvo.Modules.Cafe.Application.Orders;

/// <summary>
/// A table's guests are gone (paid, bill cancelled, or moved to another table) → its QR changes, so whoever kept a
/// photo of it cannot send orders onto the next guests' bill. Does not save.
/// </summary>
internal static class TableQrRotation
{
    /// <param name="leavingOrderId">The bill that just left the table (its new state may not be saved yet).</param>
    public static async Task RotateQrIfVacated(this AppDbContext db, Guid? tableId, Guid leavingOrderId, CancellationToken ct)
    {
        if (tableId == null) return;
        var anotherBillOpen = await db.Set<CafeOrder>()
            .AnyAsync(o => o.TableId == tableId && o.Status == OrderStatus.Open && o.Id != leavingOrderId, ct);
        if (anotherBillOpen) return;
        var table = await db.Set<DiningTable>().FindAsync([tableId.Value], ct);
        table?.RotateQr();
    }
}
