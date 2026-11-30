using Cenvo.Modules.Cafe.Domain;
using Cenvo.Modules.CarWash.Application.Reports;
using Cenvo.Modules.CarWash.Domain;
using Cenvo.Modules.Retail.Domain;

namespace Cenvo.Modules.Reports.Application.Profit;

/// <summary>
/// Sales of café, car wash and appliances per (branch, Vietnam day), each business grouped in SQL. Branch-filtered like
/// every source document; wash packages (chain-wide) are filtered by the selling branch.
/// </summary>
public class SalesFiguresQueryService(AppDbContext db, ISaleCostQuery costs, ICurrentUser user)
{
    public async Task<List<BranchDaySales>> Daily(DateTime fromUtc, DateTime toUtc, CancellationToken ct)
    {
        var cafe = await CafeDays(fromUtc, toUtc, ct);
        var wash = await WashDays(fromUtc, toUtc, ct);
        var packages = await MembershipDays(fromUtc, toUtc, ct);
        var invoices = await InvoiceDays(fromUtc, toUtc, ct);
        var returns = await ReturnDays(fromUtc, toUtc, ct);

        var figures =
            cafe.Select(d => (d.Key, new SalesFigures { CafeOrders = d.Count, CafeRevenue = d.Revenue, CafeCost = d.Cost }))
            .Concat(wash.Select(d => (d.Key, new SalesFigures
            {
                WashTickets = d.Count, WashRevenue = d.Revenue, WashSupplies = d.Cost, Commission = d.Commission,
            })))
            .Concat(packages.Select(d => (d.Key, new SalesFigures { MembershipRevenue = d.Revenue })))
            .Concat(invoices.Select(d => (d.Key, new SalesFigures { RetailInvoices = d.Count, RetailRevenue = d.Revenue, RetailCost = d.Cost })))
            .Concat(returns.Select(d => (d.Key, new SalesFigures { RetailRevenue = -d.Revenue, RetailCost = -d.Cost })));

        return figures
            .GroupBy(x => x.Key)
            .Select(g => new BranchDaySales(g.Key.BranchId, g.Key.Date, SalesFigures.Sum(g.Select(x => x.Item2))))
            .OrderBy(d => d.Date)
            .ToList();
    }

    /// <summary>Totals of one (branch, day) bucket of one source, as grouped in SQL.</summary>
    private class DayRow
    {
        public required Guid BranchId { get; init; }
        public required DateTime Day { get; init; }
        public required int Count { get; init; }
        public required decimal Revenue { get; init; }
        public decimal Cost { get; init; }
        public decimal Commission { get; init; }

        public (Guid BranchId, DateOnly Date) Key => (BranchId, DateOnly.FromDateTime(Day));
    }

    private Task<List<DayRow>> CafeDays(DateTime fromUtc, DateTime toUtc, CancellationToken ct) =>
        (from order in db.Set<CafeOrder>().AsNoTracking()
         where order.Status == OrderStatus.Paid && order.PaidAt >= fromUtc && order.PaidAt < toUtc
         join cost in costs.PostedCosts(CafeOrder.StockRefType) on order.Id equals cost.RefId into orderCosts
         from cost in orderCosts.DefaultIfEmpty()
         let day = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(order.PaidAt!.Value, VnTime.ZoneId).Date
         group new { order.Total, Cost = (decimal?)cost.Cost ?? 0 } by new { order.BranchId, Day = day } into g
         select new DayRow
         {
             BranchId = g.Key.BranchId, Day = g.Key.Day, Count = g.Count(), Revenue = g.Sum(x => x.Total), Cost = g.Sum(x => x.Cost),
         })
        .ToListAsync(ct);

    private Task<List<DayRow>> WashDays(DateTime fromUtc, DateTime toUtc, CancellationToken ct) =>
        (from ticket in db.Set<WashTicket>().AsNoTracking().PaidBetween(fromUtc, toUtc)
         join cost in costs.PostedCosts(WashTicket.StockRefType) on ticket.Id equals cost.RefId into ticketCosts
         from cost in ticketCosts.DefaultIfEmpty()
         let day = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(ticket.PaidAt!.Value, VnTime.ZoneId).Date
         group new { ticket.Total, Cost = (decimal?)cost.Cost ?? 0, Commission = ticket.Staff.Sum(s => s.Commission) }
             by new { ticket.BranchId, Day = day } into g
         select new DayRow
         {
             BranchId = g.Key.BranchId, Day = g.Key.Day, Count = g.Count(), Revenue = g.Sum(x => x.Total),
             Cost = g.Sum(x => x.Cost), Commission = g.Sum(x => x.Commission),
         })
        .ToListAsync(ct);

    private Task<List<DayRow>> MembershipDays(DateTime fromUtc, DateTime toUtc, CancellationToken ct) =>
        db.Set<CustomerMembership>().AsNoTracking().SoldBetween(user, fromUtc, toUtc)
            .GroupBy(m => new { m.SoldBranchId, Day = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(m.PaidAt, VnTime.ZoneId).Date })
            .Select(g => new DayRow { BranchId = g.Key.SoldBranchId, Day = g.Key.Day, Count = g.Count(), Revenue = g.Sum(m => m.Price) })
            .ToListAsync(ct);

    private Task<List<DayRow>> InvoiceDays(DateTime fromUtc, DateTime toUtc, CancellationToken ct) =>
        (from invoice in db.Set<RetailInvoice>().AsNoTracking()
         where invoice.Status == InvoiceStatus.Issued && invoice.IssuedAt >= fromUtc && invoice.IssuedAt < toUtc
         join cost in costs.PostedCosts(RetailInvoice.StockRefType) on invoice.Id equals cost.RefId into invoiceCosts
         from cost in invoiceCosts.DefaultIfEmpty()
         let day = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(invoice.IssuedAt, VnTime.ZoneId).Date
         group new { invoice.Total, Cost = (decimal?)cost.Cost ?? 0 } by new { invoice.BranchId, Day = day } into g
         select new DayRow
         {
             BranchId = g.Key.BranchId, Day = g.Key.Day, Count = g.Count(), Revenue = g.Sum(x => x.Total), Cost = g.Sum(x => x.Cost),
         })
        .ToListAsync(ct);

    /// <summary>Returned goods: value taken off sales, and their cost (at the original sale cost) put back in stock.</summary>
    private Task<List<DayRow>> ReturnDays(DateTime fromUtc, DateTime toUtc, CancellationToken ct) =>
        (from ret in db.Set<SalesReturn>().AsNoTracking()
         where ret.Status == DocumentStatus.Posted && ret.At >= fromUtc && ret.At < toUtc
         join cost in costs.PostedCosts(SalesReturn.StockRefType) on ret.Id equals cost.RefId into returnCosts
         from cost in returnCosts.DefaultIfEmpty()
         let day = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(ret.At, VnTime.ZoneId).Date
         group new { ret.Total, Cost = (decimal?)cost.Cost ?? 0 } by new { ret.BranchId, Day = day } into g
         select new DayRow
         {
             BranchId = g.Key.BranchId, Day = g.Key.Day, Count = g.Count(), Revenue = g.Sum(x => x.Total), Cost = g.Sum(x => x.Cost),
         })
        .ToListAsync(ct);
}
