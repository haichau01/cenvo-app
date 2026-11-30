using Cenvo.Modules.Retail.Application.Cash;
using Cenvo.Modules.Retail.Application.Customers;
using Cenvo.Modules.Retail.Application.Sales;

namespace Cenvo.Modules.Retail.Application.Invoices;

/// <summary>Issues and cancels appliance invoices. Stock and serials follow through domain events.</summary>
public class InvoiceService(
    AppDbContext db,
    SaleProductQueryService saleProducts,
    CustomerQueryService customers,
    CashPostingService cash,
    IManagerApproval managerApproval,
    IDocumentNumberGenerator numbers,
    ICurrentUser user)
{
    public async Task<Guid> Create(InvoiceInput input, CancellationToken ct)
    {
        var branchId = user.BranchId ?? throw new BusinessException(RetailErrors.NoBranch);
        var customer = input.CustomerId == null ? null
            : await db.Set<RetailCustomer>().FirstOrDefaultAsync(c => c.Id == input.CustomerId, ct)
              ?? throw new NotFoundException("khách hàng", input.CustomerId);
        var groupName = customer?.GroupId == null ? null
            : await db.Set<CustomerGroup>().Where(g => g.Id == customer.GroupId).Select(g => g.Name).FirstOrDefaultAsync(ct);

        var products = await saleProducts.ForSale(input.Lines.Select(l => l.ProductId), customer?.GroupId, ct);
        var lines = input.Lines.Select(l => RetailInvoiceLine.Create(products[l.ProductId], l.Quantity, l.UnitPrice,
            NormalizeSerials(l.Serials))).ToList();

        var now = DateTime.UtcNow;
        var invoice = RetailInvoice.Create(branchId, await numbers.Next(branchId, RetailInvoice.CodePrefix, now, ct), now, customer,
            groupName, user.UserId!.Value, user.FullName, input.Note);
        invoice.Issue(lines, input.Discount, await Approval(input.Approval, branchId, ct));
        db.Add(invoice);

        await cash.PayAtSale(invoice, input.Payments.Select(p => (p.Fund, p.Amount)), ct);
        if (invoice.Due > 0) await EnsureCredit(customer, invoice.Due, ct);
        await db.SaveChangesAsync(ct);
        return invoice.Id;
    }

    /// <summary>Cancels an invoice nobody has paid off or returned goods against: its sale receipts and stock are reversed.</summary>
    public async Task Cancel(Guid id, string reason, CancellationToken ct)
    {
        var invoice = await db.Set<RetailInvoice>().Include(i => i.Lines).FirstOrDefaultAsync(i => i.Id == id, ct)
                      ?? throw new NotFoundException("hóa đơn", id);
        var entries = await cash.EntriesOf([id], ct);
        if (entries.Any(e => e.RefId != invoice.Id)) throw new BusinessException(RetailErrors.InvoiceHasCollections);

        invoice.Cancel(reason, DateTime.UtcNow);
        var invoices = new Dictionary<Guid, RetailInvoice> { [invoice.Id] = invoice };
        foreach (var entry in entries) entry.Cancel(reason, invoices);
        await db.SaveChangesAsync(ct);
    }

    public static IReadOnlyList<string> NormalizeSerials(IEnumerable<string>? serials) =>
        (serials ?? []).Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim().ToUpperInvariant()).ToList();

    private async Task EnsureCredit(RetailCustomer? customer, decimal due, CancellationToken ct)
    {
        if (customer == null) throw new BusinessException(RetailErrors.DebtNeedsCustomer);
        customer.EnsureCredit(await customers.Debt(customer.Id, ct) + due);
    }

    /// <summary>A signed-in manager approves their own sale; otherwise the typed manager account is checked.</summary>
    private async Task<ManagerApproval?> Approval(ApprovalCredentials? credentials, Guid branchId, CancellationToken ct)
    {
        if (user.IsManager()) return new ManagerApproval(user.UserId!.Value, user.FullName);
        return credentials == null ? null : await managerApproval.Approve(credentials.UserName, credentials.Password, branchId, ct);
    }
}
