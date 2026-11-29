namespace Cenvo.Modules.Retail.Application.Cash;

/// <summary>Creates numbered cash entries (PT receipts / PC payments). Does not call SaveChanges.</summary>
public class CashPostingService(AppDbContext db, IDocumentNumberGenerator numbers, ICurrentUser user)
{
    public async Task<CashEntry> Add(Guid branchId, CashFund fund, CashDirection direction, CashCategory category, decimal amount,
        string? partnerName, string? note, DateTime at, CancellationToken ct)
    {
        var code = await numbers.Next(branchId, CashEntry.PrefixFor(direction), at, ct);
        var entry = CashEntry.Create(branchId, code, at, fund, direction, category, amount, partnerName, note, user.FullName);
        db.Add(entry);
        return entry;
    }

    /// <summary>Money paid when the invoice is issued, one entry per fund used.</summary>
    public async Task PayAtSale(RetailInvoice invoice, IEnumerable<(CashFund Fund, decimal Amount)> payments, CancellationToken ct)
    {
        foreach (var (fund, amount) in payments.GroupBy(p => p.Fund).Select(g => (g.Key, g.Sum(p => p.Amount))).Where(p => p.Item2 != 0))
        {
            var entry = await Add(invoice.BranchId, fund, CashDirection.In, CashCategory.Sale, amount, invoice.CustomerName,
                $"Thu tiền hóa đơn {invoice.Code}", invoice.IssuedAt, ct);
            entry.For(invoice, RetailInvoice.StockRefType, invoice.Id, invoice.Code);
        }
    }

    /// <summary>Posted entries that paid (or refunded) the given invoices, with their allocations, tracked.</summary>
    public Task<List<CashEntry>> EntriesOf(IEnumerable<Guid> invoiceIds, CancellationToken ct)
    {
        var ids = invoiceIds.ToList();
        return db.Set<CashEntry>().Include(e => e.Allocations)
            .Where(e => e.Status == DocumentStatus.Posted && e.Allocations.Any(a => ids.Contains(a.InvoiceId)))
            .ToListAsync(ct);
    }

    /// <summary>Balance of one fund of the current branch (posted entries).</summary>
    public Task<decimal> Balance(CashFund fund, CancellationToken ct) =>
        db.Set<CashEntry>().Where(e => e.Fund == fund && e.Status == DocumentStatus.Posted)
            .SumAsync(e => e.Direction == CashDirection.In ? e.Amount : -e.Amount, ct);
}
