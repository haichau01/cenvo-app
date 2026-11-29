using Cenvo.Modules.Retail.Application.Customers;

namespace Cenvo.Modules.Retail.Application.Cash;

public record PayableDto
{
    public required Guid SupplierId { get; init; }
    public required string SupplierCode { get; init; }
    public required string SupplierName { get; init; }
    public required decimal Purchased { get; init; }
    public required decimal Paid { get; init; }
    public decimal Balance => Purchased - Paid;
}

public record ReceivableDto
{
    public required Guid CustomerId { get; init; }
    public required string CustomerName { get; init; }
    public string? CustomerPhone { get; init; }
    public required int InvoiceCount { get; init; }
    public required decimal Debt { get; init; }
    public required DateTime OldestInvoiceAt { get; init; }
}

/// <summary>What customers owe this branch and what this branch owes suppliers (posted purchase receipts − payments).</summary>
public class DebtQueryService(AppDbContext db, IPurchaseQuery purchases)
{
    public Task<List<ReceivableDto>> Receivables(CancellationToken ct) =>
        db.Set<RetailInvoice>().AsNoTracking().Owing()
            .Where(i => i.CustomerId != null)
            .GroupBy(i => new { CustomerId = i.CustomerId!.Value, i.CustomerName, i.CustomerPhone })
            .Select(g => new ReceivableDto
            {
                CustomerId = g.Key.CustomerId, CustomerName = g.Key.CustomerName ?? "", CustomerPhone = g.Key.CustomerPhone,
                InvoiceCount = g.Count(), Debt = g.Sum(i => i.Total - i.Returned - i.Paid), OldestInvoiceAt = g.Min(i => i.IssuedAt),
            })
            .OrderByDescending(r => r.Debt)
            .Take(Limits.MaxListSize)
            .ToListAsync(ct);

    public async Task<List<PayableDto>> Payables(CancellationToken ct)
    {
        var bought = await purchases.PostedPurchases().GroupBy(p => p.SupplierId)
            .Select(g => new { SupplierId = g.Key, Amount = g.Sum(p => p.Amount) })
            .ToDictionaryAsync(x => x.SupplierId, x => x.Amount, ct);
        var paid = await SupplierPayments().GroupBy(e => e.SupplierId!.Value)
            .Select(g => new { SupplierId = g.Key, Amount = g.Sum(e => e.Amount) })
            .ToDictionaryAsync(x => x.SupplierId, x => x.Amount, ct);
        var names = await purchases.Suppliers(bought.Keys.Union(paid.Keys), ct);

        return names.Values
            .Select(s => new PayableDto
            {
                SupplierId = s.Id, SupplierCode = s.Code, SupplierName = s.Name,
                Purchased = bought.GetValueOrDefault(s.Id), Paid = paid.GetValueOrDefault(s.Id),
            })
            .Where(p => p.Balance != 0)
            .OrderByDescending(p => p.Balance)
            .ToList();
    }

    public async Task<decimal> SupplierBalance(Guid supplierId, CancellationToken ct) =>
        await purchases.PostedPurchases().Where(p => p.SupplierId == supplierId).SumAsync(p => p.Amount, ct)
        - await SupplierPayments().Where(e => e.SupplierId == supplierId).SumAsync(e => e.Amount, ct);

    private IQueryable<CashEntry> SupplierPayments() =>
        db.Set<CashEntry>().AsNoTracking()
            .Where(e => e.Category == CashCategory.SupplierPayment && e.Status == DocumentStatus.Posted && e.SupplierId != null);
}
