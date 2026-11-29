namespace Cenvo.Modules.Retail.Application.Customers;

public record CustomerDto
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required string Phone { get; init; }
    public Guid? GroupId { get; init; }
    public string? GroupName { get; init; }
    public string? Address { get; init; }
    public string? TaxCode { get; init; }
    public required decimal CreditLimit { get; init; }
    public string? Note { get; init; }
    /// <summary>Owed to the current branch.</summary>
    public required decimal Debt { get; init; }
}

public static class InvoiceQueries
{
    /// <summary>Issued invoices with money still owed (current branch).</summary>
    public static IQueryable<RetailInvoice> Owing(this IQueryable<RetailInvoice> invoices) =>
        invoices.Where(i => i.Status == InvoiceStatus.Issued && i.Total - i.Returned - i.Paid > 0);
}

public class CustomerQueryService(AppDbContext db)
{
    /// <summary>Customers matching a name or phone, with what they owe this branch.</summary>
    public Task<List<CustomerDto>> Search(string? q, bool owingOnly, CancellationToken ct)
    {
        var customers = db.Set<RetailCustomer>().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var digits = new string(q.Where(char.IsDigit).ToArray());
            customers = customers.Where(c => EF.Functions.ILike(c.Name, $"%{q.Trim()}%") || (digits.Length >= 3 && c.Phone.Contains(digits)));
        }
        var rows = Project(customers);
        if (owingOnly) rows = rows.Where(c => c.Debt > 0);
        return rows.OrderBy(c => c.Name).Take(Limits.MaxListSize).ToListAsync(ct);
    }

    public async Task<CustomerDto> Get(Guid id, CancellationToken ct) =>
        await Project(db.Set<RetailCustomer>().AsNoTracking().Where(c => c.Id == id)).FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException("khách hàng", id);

    /// <summary>What a customer owes the current branch.</summary>
    public Task<decimal> Debt(Guid customerId, CancellationToken ct) =>
        db.Set<RetailInvoice>().Owing().Where(i => i.CustomerId == customerId).SumAsync(i => i.Total - i.Returned - i.Paid, ct);

    // The Owing() step cannot be called inside a projection (EF does not expand it there) → the query is a variable.
    private IQueryable<CustomerDto> Project(IQueryable<RetailCustomer> customers)
    {
        var owing = db.Set<RetailInvoice>().Owing();
        return from c in customers
        join g in db.Set<CustomerGroup>() on c.GroupId equals (Guid?)g.Id into groups
        from g in groups.DefaultIfEmpty()
        select new CustomerDto
        {
            Id = c.Id, Name = c.Name, Phone = c.Phone, GroupId = c.GroupId, GroupName = g.Name, Address = c.Address,
            TaxCode = c.TaxCode, CreditLimit = c.CreditLimit, Note = c.Note,
            Debt = owing.Where(i => i.CustomerId == c.Id).Sum(i => i.Total - i.Returned - i.Paid),
        };
    }
}
