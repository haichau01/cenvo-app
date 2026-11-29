using Cenvo.Modules.Retail.Application.Customers;

namespace Cenvo.Modules.Retail.Application.Cash;

public record ManualEntryInput(CashFund Fund, CashDirection Direction, decimal Amount, string? PartnerName, string Note,
    DateTime? At);

public record CollectInput(Guid CustomerId, CashFund Fund, decimal Amount, string? Note);

public record SupplierPaymentInput(Guid SupplierId, CashFund Fund, decimal Amount, string? Note);

/// <summary>The money book: manual receipts/payments, debt collection, paying suppliers, cancelling entries.</summary>
public class CashbookService(
    AppDbContext db,
    CashPostingService cash,
    DebtQueryService debts,
    IPurchaseQuery purchases,
    ICurrentUser user)
{
    public async Task<Guid> AddManual(ManualEntryInput input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.Note)) throw new BusinessException(RetailErrors.NoteRequired);
        var category = input.Direction == CashDirection.In ? CashCategory.OtherIncome : CashCategory.OtherExpense;
        var now = DateTime.UtcNow;
        var at = input.At?.ToUniversalTime() ?? now;
        if (at > now) throw new BusinessException(RetailErrors.EntryInFuture);
        if (input.Direction == CashDirection.Out) await EnsureFund(input.Fund, input.Amount, ct);
        var entry = await cash.Add(BranchId, input.Fund, input.Direction, category, input.Amount, input.PartnerName, input.Note, at, ct);
        await db.SaveChangesAsync(ct);
        return entry.Id;
    }

    /// <summary>A customer pays off debt: the money goes to their oldest unpaid invoices in this branch first.</summary>
    public async Task<Guid> Collect(CollectInput input, CancellationToken ct)
    {
        var customer = await db.Set<RetailCustomer>().FirstOrDefaultAsync(c => c.Id == input.CustomerId, ct)
                       ?? throw new NotFoundException("khách hàng", input.CustomerId);
        var owing = await db.Set<RetailInvoice>().Owing().Where(i => i.CustomerId == customer.Id)
            .OrderBy(i => i.IssuedAt).ToListAsync(ct);
        if (owing.Count == 0) throw new BusinessException(RetailErrors.CollectNoDebt);
        if (input.Amount > owing.Sum(i => i.Due)) throw new BusinessException(RetailErrors.CollectTooMuch);

        var entry = await cash.Add(BranchId, input.Fund, CashDirection.In, CashCategory.DebtCollection, input.Amount, customer.Name,
            input.Note ?? $"Thu nợ {customer.Name}", DateTime.UtcNow, ct);
        entry.CustomerId = customer.Id;
        var byId = owing.ToDictionary(i => i.Id);
        foreach (var (invoiceId, amount) in Money.AllocateOldestFirst(input.Amount, owing.Select(i => (i.Id, i.Due))))
            entry.Allocate(byId[invoiceId], amount);
        await db.SaveChangesAsync(ct);
        return entry.Id;
    }

    public async Task<Guid> PaySupplier(SupplierPaymentInput input, CancellationToken ct)
    {
        var supplier = (await purchases.Suppliers([input.SupplierId], ct)).GetValueOrDefault(input.SupplierId)
                       ?? throw new NotFoundException("nhà cung cấp", input.SupplierId);
        var owed = await debts.SupplierBalance(input.SupplierId, ct);
        if (input.Amount > owed) throw new BusinessException(RetailErrors.PayTooMuch);
        await EnsureFund(input.Fund, input.Amount, ct);

        var entry = await cash.Add(BranchId, input.Fund, CashDirection.Out, CashCategory.SupplierPayment, input.Amount, supplier.Name,
            input.Note ?? $"Trả tiền hàng {supplier.Name}", DateTime.UtcNow, ct);
        entry.SupplierId = supplier.Id;
        await db.SaveChangesAsync(ct);
        return entry.Id;
    }

    /// <summary>Cancels a manual entry, a debt collection or a supplier payment (sale and refund entries follow their document).</summary>
    public async Task Cancel(Guid id, string reason, CancellationToken ct)
    {
        var entry = await db.Set<CashEntry>().Include(e => e.Allocations).FirstOrDefaultAsync(e => e.Id == id, ct)
                    ?? throw new NotFoundException("phiếu thu/chi", id);
        if (entry.IsFromDocument) throw new BusinessException(RetailErrors.EntryFromDocument);
        var invoiceIds = entry.Allocations.Select(a => a.InvoiceId).ToList();
        var invoices = await db.Set<RetailInvoice>().Where(i => invoiceIds.Contains(i.Id)).ToDictionaryAsync(i => i.Id, ct);
        entry.Cancel(reason, invoices);
        await db.SaveChangesAsync(ct);
    }

    private Guid BranchId => user.BranchId ?? throw new BusinessException(RetailErrors.NoBranch);

    private async Task EnsureFund(CashFund fund, decimal amount, CancellationToken ct)
    {
        if (await cash.Balance(fund, ct) < amount) throw new BusinessException(RetailErrors.NotEnoughFund);
    }
}
