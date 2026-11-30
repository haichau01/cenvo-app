namespace Cenvo.Modules.Retail.Application.Customers;

public record CustomerInput(string Name, string? Phone, Guid? GroupId, string? Address, string? TaxCode, decimal CreditLimit,
    string? Note);

public class CustomerService(AppDbContext db, ICurrentUser user)
{
    public async Task<Guid> Save(Guid? id, CustomerInput input, CancellationToken ct)
    {
        var phone = PhoneNumber.Normalize(input.Phone);
        if (phone != null && await db.Set<RetailCustomer>().AnyAsync(c => c.Phone == phone && c.Id != id, ct))
            throw new BusinessException(RetailErrors.PhoneTaken);
        if (input.GroupId != null && !await db.Set<CustomerGroup>().AnyAsync(g => g.Id == input.GroupId, ct))
            throw new NotFoundException("nhóm khách", input.GroupId);

        var customer = id == null ? db.Add(new RetailCustomer()).Entity : await Load(id.Value, ct);
        // Only managers set how much a customer may owe; others keep the current limit (0 for a new customer).
        var creditLimit = user.IsManager() ? input.CreditLimit : customer.CreditLimit;
        customer.Update(input.Name, phone, input.GroupId, input.Address, input.TaxCode, creditLimit, input.Note);
        await db.SaveChangesAsync(ct);
        return customer.Id;
    }

    public async Task Delete(Guid id, CancellationToken ct)
    {
        var customer = await Load(id, ct);
        // Debt in any branch blocks the delete → technical check across branches (no data is returned).
        var owes = await db.Set<RetailInvoice>().IgnoreQueryFilters().Owing().AnyAsync(i => i.CustomerId == id, ct);
        if (owes) throw new BusinessException(RetailErrors.CustomerHasDebt);
        db.Remove(customer);
        await db.SaveChangesAsync(ct);
    }

    private async Task<RetailCustomer> Load(Guid id, CancellationToken ct) =>
        await db.Set<RetailCustomer>().FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw new NotFoundException("khách hàng", id);
}
