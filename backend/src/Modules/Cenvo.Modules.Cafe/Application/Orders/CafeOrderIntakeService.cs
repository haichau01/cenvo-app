namespace Cenvo.Modules.Cafe.Application.Orders;

/// <summary>Café side of online ordering: turns an accepted online order into a take-away order. Does not save.</summary>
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
            // Prices come from the online order: the customer pays what they were shown, even if the menu changed since.
            var toppings = line.Toppings
                .Select(t => CafeOrderLineTopping.From(new MenuPrice(t.ProductId, t.Name, t.UnitPrice), t.Quantity))
                .ToList();
            order.AddLine(new MenuPrice(line.ProductId, line.Name, line.UnitPrice), line.Quantity, toppings, line.Note);
        }
        order.SendToKitchen(now);
        if (request.PaidInShiftId is { } shiftId)
            order.Pay(shiftId, user.UserId, [new TenderedPayment(PaymentMethod.Transfer, order.Total, request.PaymentReference)], now);

        db.Add(order);
        return new IntakeResult(order.Id, order.Code, order.Total);
    }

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
