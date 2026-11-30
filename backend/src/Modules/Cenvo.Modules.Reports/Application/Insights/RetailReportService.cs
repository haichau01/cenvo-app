using Cenvo.Modules.Inventory.Domain;
using Cenvo.Modules.Retail.Application.Cash;
using Cenvo.Modules.Retail.Application.Customers;
using Cenvo.Modules.Retail.Domain;

namespace Cenvo.Modules.Reports.Application.Insights;

public record RetailProductRow
{
    public required Guid ProductId { get; init; }
    public required string ProductName { get; init; }
    public required decimal SoldQuantity { get; init; }
    public required decimal ReturnedQuantity { get; init; }
    /// <summary>Line amounts of what was kept (before the invoice-level discount).</summary>
    public required decimal Revenue { get; init; }
    public decimal Cost { get; init; }
    public decimal GrossProfit => Revenue - Cost;
}

public record RetailGroupRow
{
    public required string GroupName { get; init; }
    public required int Invoices { get; init; }
    /// <summary>Invoice totals − returns.</summary>
    public required decimal Revenue { get; init; }
    public required decimal Due { get; init; }
}

/// <summary>What customers owe now, by age of the invoice.</summary>
public record DebtAgingDto(decimal UpTo30, decimal UpTo60, decimal UpTo90, decimal Over90)
{
    public decimal Total => UpTo30 + UpTo60 + UpTo90 + Over90;
}

/// <param name="ByProduct">Invoices issued in the period; their returns and cost of goods, whenever posted.</param>
public record RetailReport(DateOnly From, DateOnly To, List<RetailProductRow> ByProduct, List<RetailGroupRow> ByGroup,
    DebtAgingDto Aging, List<ReceivableDto> TopDebtors);

/// <summary>Appliance sales by product and customer group, plus the age of what customers owe.</summary>
public class RetailReportService(AppDbContext db, DebtQueryService debts)
{
    public const string RetailGroup = "Khách lẻ";
    private const int TopDebtorCount = 10;

    public async Task<RetailReport> Sales(DateOnly from, DateOnly to, CancellationToken ct)
    {
        ReportPeriod.EnsureDays(from, to);
        var (fromUtc, toUtc) = ReportPeriod.Utc(from, to);
        var invoices = db.Set<RetailInvoice>().AsNoTracking()
            .Where(i => i.Status == InvoiceStatus.Issued && i.IssuedAt >= fromUtc && i.IssuedAt < toUtc);

        return new RetailReport(from, to,
            ByProduct: await ByProduct(invoices, ct),
            ByGroup: await ByGroup(invoices, ct),
            Aging: await Aging(VnTime.Today, ct),
            TopDebtors: (await debts.Receivables(ct)).Take(TopDebtorCount).ToList());
    }

    private async Task<List<RetailProductRow>> ByProduct(IQueryable<RetailInvoice> invoices, CancellationToken ct)
    {
        var rows = await invoices.SelectMany(i => i.Lines)
            .GroupBy(l => new { l.ProductId, l.ProductName })
            .OrderByDescending(g => g.Sum(l => l.UnitPrice * (l.Quantity - l.ReturnedQuantity)))
            .Take(Limits.MaxListSize)
            .Select(g => new RetailProductRow
            {
                ProductId = g.Key.ProductId, ProductName = g.Key.ProductName,
                SoldQuantity = g.Sum(l => l.Quantity), ReturnedQuantity = g.Sum(l => l.ReturnedQuantity),
                Revenue = g.Sum(l => Math.Round(l.UnitPrice * (l.Quantity - l.ReturnedQuantity), 0)),
            })
            .ToListAsync(ct);
        var costs = await CostByProduct(invoices, ct);
        return rows.Select(r => r with { Cost = costs.GetValueOrDefault(r.ProductId) }).ToList();
    }

    /// <summary>Posted sale issues of these invoices − posted return receipts of their returns, per product.</summary>
    private async Task<Dictionary<Guid, decimal>> CostByProduct(IQueryable<RetailInvoice> invoices, CancellationToken ct)
    {
        var invoiceIds = invoices.Select(i => i.Id);
        var returnIds = db.Set<SalesReturn>().Where(r => invoiceIds.Contains(r.InvoiceId)).Select(r => r.Id);
        var lines = await db.Set<StockDocument>().AsNoTracking()
            .Where(d => d.Status == DocumentStatus.Posted && d.RefId != null
                        && ((d.RefType == RetailInvoice.StockRefType && invoiceIds.Contains(d.RefId.Value))
                            || (d.RefType == SalesReturn.StockRefType && returnIds.Contains(d.RefId.Value))))
            .SelectMany(d => d.Lines.Select(l => new { l.ProductId, Amount = d.RefType == SalesReturn.StockRefType ? -l.Amount : l.Amount }))
            .GroupBy(l => l.ProductId)
            .Select(g => new { ProductId = g.Key, Cost = g.Sum(l => l.Amount) })
            .ToListAsync(ct);
        return lines.ToDictionary(l => l.ProductId, l => l.Cost);
    }

    private static Task<List<RetailGroupRow>> ByGroup(IQueryable<RetailInvoice> invoices, CancellationToken ct) =>
        invoices.GroupBy(i => i.GroupName ?? RetailGroup)
            .OrderByDescending(g => g.Sum(i => i.Total - i.Returned))
            .Select(g => new RetailGroupRow
            {
                GroupName = g.Key, Invoices = g.Count(), Revenue = g.Sum(i => i.Total - i.Returned),
                Due = g.Sum(i => i.Total - i.Returned - i.Paid),
            })
            .ToListAsync(ct);

    /// <summary>All invoices still owed (any period), bucketed by age in one SQL aggregate.</summary>
    private async Task<DebtAgingDto> Aging(DateOnly today, CancellationToken ct)
    {
        var since30 = DebtAging.IssuedSinceUtc(today, DebtAging.BucketDays[0]);
        var since60 = DebtAging.IssuedSinceUtc(today, DebtAging.BucketDays[1]);
        var since90 = DebtAging.IssuedSinceUtc(today, DebtAging.BucketDays[2]);
        var aging = await db.Set<RetailInvoice>().AsNoTracking().Owing()
            .GroupBy(_ => 1)
            .Select(g => new DebtAgingDto(
                g.Sum(i => i.IssuedAt >= since30 ? i.Total - i.Returned - i.Paid : 0),
                g.Sum(i => i.IssuedAt < since30 && i.IssuedAt >= since60 ? i.Total - i.Returned - i.Paid : 0),
                g.Sum(i => i.IssuedAt < since60 && i.IssuedAt >= since90 ? i.Total - i.Returned - i.Paid : 0),
                g.Sum(i => i.IssuedAt < since90 ? i.Total - i.Returned - i.Paid : 0)))
            .FirstOrDefaultAsync(ct);
        return aging ?? new DebtAgingDto(0, 0, 0, 0);
    }
}
