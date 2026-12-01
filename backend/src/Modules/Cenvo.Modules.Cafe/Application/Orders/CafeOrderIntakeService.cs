namespace Cenvo.Modules.Cafe.Application.Orders;

/// <summary>
/// Café side of online ordering: turns an accepted online order into a take-away order, or adds approved table-QR
/// items to the table's bill. Does not save.
/// </summary>
public class CafeOrderIntakeService(AppDbContext db, IDocumentNumberGenerator numbers, ICurrentUser user) : ICafeOrderIntake
{
    public async Task<IntakeResult> TakeAway(Guid branchId, IntakeRequest request, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var code = await numbers.Next(branchId, CafeOrder.CodePrefix, now, ct);
        var order = CafeOrder.Open(branchId, code, OrderType.TakeAway, tableId: null, request.CustomerLabel);
        order.UpdateInfo(request.CustomerLabel, request.Note);
        foreach (var line in request.Lines)
        {
            var (item, toppings) = AtAgreedPrices(line);
            order.AddLine(item, line.Quantity, toppings, line.Note);
        }
        order.SendToKitchen(now);
        if (request.PaidInShiftId is { } shiftId)
            order.Pay(shiftId, user.UserId, [new TenderedPayment(PaymentMethod.Transfer, order.Total, request.PaymentReference)], now);

        db.Add(order);
        return new IntakeResult(order.Id, order.Code, order.Total);
    }

    public async Task<IntakeResult> AddToTable(Guid branchId, Guid tableId, IReadOnlyList<IntakeLine> lines, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var order = await db.FindOpenOrderAtTable(tableId, ct);
        if (order == null)
        {
            await db.EnsureTableExists(tableId, ct);
            var code = await numbers.Next(branchId, CafeOrder.CodePrefix, now, ct);
            order = CafeOrder.Open(branchId, code, OrderType.DineIn, tableId, customerName: null);
            db.Add(order);
        }
        foreach (var line in lines)
        {
            var (item, toppings) = AtAgreedPrices(line);
            order.AddApprovedGuestLine(item, line.Quantity, toppings, line.Note, now);
        }
        return new IntakeResult(order.Id, order.Code, order.Total);
    }

    public Task<TableRef?> TableByQr(string qrToken, CancellationToken ct) =>
        db.Set<DiningTable>().AsNoTracking()
            .Where(t => t.QrToken == qrToken)
            .Select(t => new TableRef(t.Id, t.Name))
            .FirstOrDefaultAsync(ct);

    /// <summary>Prices come from the online order: the customer pays what they were shown, even if the menu changed since.</summary>
    private static (MenuPrice Item, List<CafeOrderLineTopping> Toppings) AtAgreedPrices(IntakeLine line) =>
        (new MenuPrice(line.ProductId, line.Name, line.UnitPrice),
         line.Toppings.Select(t => CafeOrderLineTopping.From(new MenuPrice(t.ProductId, t.Name, t.UnitPrice), t.Quantity)).ToList());

    public async Task<Dictionary<Guid, CafeOrderProgress>> Progress(IReadOnlyCollection<Guid> orderIds, CancellationToken ct)
    {
        var rows = await db.Set<CafeOrder>().AsNoTracking()
            .Where(o => orderIds.Contains(o.Id))
            .Select(o => new ProgressRow
            {
                Id = o.Id,
                Cancelled = o.Status == OrderStatus.Cancelled,
                AllCollected = o.Lines.All(l => l.KitchenStatus == KitchenStatus.Served),
                AllMade = o.Lines.All(l => l.KitchenStatus >= KitchenStatus.Done),
            })
            .ToListAsync(ct);
        return rows.ToDictionary(r => r.Id, r => r.ToProgress());
    }

    private class ProgressRow
    {
        public Guid Id { get; init; }
        public bool Cancelled { get; init; }
        public bool AllCollected { get; init; }
        public bool AllMade { get; init; }

        public CafeOrderProgress ToProgress()
        {
            if (Cancelled) return CafeOrderProgress.Cancelled;
            if (AllCollected) return CafeOrderProgress.Collected;
            return AllMade ? CafeOrderProgress.Ready : CafeOrderProgress.Preparing;
        }
    }
}
