using Cenvo.Modules.Retail.Application.Customers;

namespace Cenvo.Modules.Retail.Application.Invoices;

public class InvoiceQueryService(AppDbContext db, IBranchDirectory branches)
{
    public Task<List<InvoiceSummaryDto>> List(InvoiceFilter filter, CancellationToken ct)
    {
        var invoices = db.Set<RetailInvoice>().AsNoTracking();
        if (filter.From != null) invoices = invoices.Where(i => i.IssuedAt >= VnTime.StartOfDayUtc(filter.From.Value));
        if (filter.To != null) invoices = invoices.Where(i => i.IssuedAt < VnTime.StartOfDayUtc(filter.To.Value.AddDays(1)));
        if (filter.CustomerId != null) invoices = invoices.Where(i => i.CustomerId == filter.CustomerId);
        if (filter.Status != null) invoices = invoices.Where(i => i.Status == filter.Status);
        if (filter.OwingOnly == true) invoices = invoices.Owing();
        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var q = filter.Q.Trim();
            invoices = invoices.Where(i => i.Code.Contains(q.ToUpper()) || EF.Functions.ILike(i.CustomerName!, $"%{q}%")
                                           || i.CustomerPhone!.Contains(q));
        }
        return invoices.OrderByDescending(i => i.IssuedAt).Take(Limits.MaxListSize).Select(Summary()).ToListAsync(ct);
    }

    public async Task<InvoiceDetailDto> Get(Guid id, CancellationToken ct)
    {
        var invoice = await db.Set<RetailInvoice>().AsNoTracking().Include(i => i.Lines).FirstOrDefaultAsync(i => i.Id == id, ct)
                      ?? throw new NotFoundException("hóa đơn", id);
        var payments = await (from a in db.Set<CashAllocation>()
                              join e in db.Set<CashEntry>() on a.EntryId equals e.Id
                              where a.InvoiceId == id && e.Status == DocumentStatus.Posted
                              orderby e.At
                              select new InvoicePaymentDto
                              {
                                  EntryId = e.Id, Code = e.Code, At = e.At, Fund = e.Fund, Category = e.Category,
                                  Amount = e.Direction == CashDirection.In ? a.Amount : -a.Amount,
                              }).ToListAsync(ct);
        var returns = await db.Set<SalesReturn>().AsNoTracking().Where(r => r.InvoiceId == id).OrderBy(r => r.At)
            .Select(r => new InvoiceReturnDto
            {
                Id = r.Id, Code = r.Code, At = r.At, Reason = r.Reason, Total = r.Total, Refund = r.Refund, Status = r.Status,
            }).ToListAsync(ct);

        return new InvoiceDetailDto
        {
            Header = ToSummary(invoice), Subtotal = invoice.Subtotal, Discount = invoice.Discount, Note = invoice.Note,
            ApprovedByName = invoice.ApprovedByName, CancelReason = invoice.CancelReason,
            Lines = invoice.Lines.OrderBy(l => l.ProductName).Select(l => new InvoiceLineDto
            {
                Id = l.Id, ProductId = l.ProductId, ProductCode = l.ProductCode, ProductName = l.ProductName, UnitName = l.UnitName,
                Quantity = l.Quantity, ListPrice = l.ListPrice, UnitPrice = l.UnitPrice, Amount = l.Amount,
                WarrantyMonths = l.WarrantyMonths, WarrantyUntil = WarrantyPeriod.Until(invoice.IssuedAt, l.WarrantyMonths),
                Serials = l.Serials, ReturnedQuantity = l.ReturnedQuantity, ReturnedSerials = l.ReturnedSerials,
            }).ToList(),
            Payments = payments, Returns = returns, Branch = await branches.Contact(invoice.BranchId, ct),
        };
    }

    private static readonly Func<RetailInvoice, InvoiceSummaryDto> ToSummary = Summary().Compile();

    private static System.Linq.Expressions.Expression<Func<RetailInvoice, InvoiceSummaryDto>> Summary() => i => new InvoiceSummaryDto
    {
        Id = i.Id, Code = i.Code, IssuedAt = i.IssuedAt, Status = i.Status, CustomerName = i.CustomerName,
        CustomerPhone = i.CustomerPhone, GroupName = i.GroupName, SellerName = i.SellerName, Total = i.Total, Returned = i.Returned,
        Paid = i.Paid, Due = i.Status == InvoiceStatus.Issued ? i.Total - i.Returned - i.Paid : 0,
    };
}
