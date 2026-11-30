using Cenvo.Modules.Retail.Application.Cash;
using Cenvo.Modules.Retail.Application.Invoices;

namespace Cenvo.Modules.Retail.Application.Returns;

public record ReturnLineInput(Guid InvoiceLineId, decimal Quantity, string[]? Serials);

/// <param name="RefundFund">Fund the refund is paid from (when the customer had paid more than the new total).</param>
public record ReturnInput(Guid InvoiceId, ReturnLineInput[] Lines, string Reason, CashFund RefundFund = CashFund.Cash);

/// <summary>Customer returns: goods back into stock at their sale cost, debt reduced, any overpayment refunded.</summary>
public class ReturnService(AppDbContext db, CashPostingService cash, IDocumentNumberGenerator numbers, ICurrentUser user)
{
    public async Task<Guid> Create(ReturnInput input, CancellationToken ct)
    {
        var invoice = await LoadInvoice(input.InvoiceId, ct);
        var now = DateTime.UtcNow;
        var code = await numbers.Next(invoice.BranchId, SalesReturn.CodePrefix, now, ct);
        var ret = SalesReturn.Create(invoice, code, now, input.Reason, user.FullName,
            input.Lines.Select(l => (l.InvoiceLineId, l.Quantity, InvoiceService.NormalizeSerials(l.Serials))).ToList());
        db.Add(ret);

        if (ret.Refund > 0)
        {
            var entry = await cash.Add(invoice.BranchId, input.RefundFund, CashDirection.Out, CashCategory.Refund, ret.Refund,
                invoice.CustomerName, $"Trả tiền hàng trả {ret.Code} (hóa đơn {invoice.Code})", now, ct);
            entry.For(invoice, SalesReturn.StockRefType, ret.Id, ret.Code);
        }
        await db.SaveChangesAsync(ct);
        return ret.Id;
    }

    /// <summary>Undoes a return: goods go back on the invoice (and out of stock), the refund entry is cancelled.</summary>
    public async Task Cancel(Guid id, string reason, CancellationToken ct)
    {
        var ret = await db.Set<SalesReturn>().Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == id, ct)
                  ?? throw new NotFoundException("phiếu trả hàng", id);
        var invoice = await LoadInvoice(ret.InvoiceId, ct);
        ret.Cancel(invoice, reason);

        var refunds = await db.Set<CashEntry>().Include(e => e.Allocations)
            .Where(e => e.RefType == SalesReturn.StockRefType && e.RefId == ret.Id && e.Status == DocumentStatus.Posted)
            .ToListAsync(ct);
        var invoices = new Dictionary<Guid, RetailInvoice> { [invoice.Id] = invoice };
        foreach (var entry in refunds) entry.Cancel(reason, invoices);
        await db.SaveChangesAsync(ct);
    }

    private async Task<RetailInvoice> LoadInvoice(Guid id, CancellationToken ct) =>
        await db.Set<RetailInvoice>().Include(i => i.Lines).FirstOrDefaultAsync(i => i.Id == id, ct)
        ?? throw new NotFoundException("hóa đơn", id);
}
