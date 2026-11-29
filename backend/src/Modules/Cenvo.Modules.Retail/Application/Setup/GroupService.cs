using Cenvo.Modules.Catalog.Domain;
using Cenvo.Modules.Retail.Application.Sales;

namespace Cenvo.Modules.Retail.Application.Setup;

public record GroupInput(string Name, string? Note);
public record GroupPriceInput(Guid ProductId, decimal? Price);

public record GroupDto
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public string? Note { get; init; }
    public required int PriceCount { get; init; }
    public required int CustomerCount { get; init; }
}

/// <summary>Customer groups and their fixed price lists (shared by every branch, managed by managers).</summary>
public class GroupService(AppDbContext db, SaleProductQueryService products)
{
    public Task<List<GroupDto>> List(CancellationToken ct) =>
        db.Set<CustomerGroup>().AsNoTracking()
            .OrderBy(g => g.Name)
            .Select(g => new GroupDto
            {
                Id = g.Id, Name = g.Name, Note = g.Note, PriceCount = g.Prices.Count,
                CustomerCount = db.Set<RetailCustomer>().Count(c => c.GroupId == g.Id),
            })
            .ToListAsync(ct);

    public async Task<Guid> Save(Guid? id, GroupInput input, CancellationToken ct)
    {
        var name = input.Name.Trim();
        if (await db.Set<CustomerGroup>().AnyAsync(g => g.Name == name && g.Id != id, ct))
            throw new BusinessException(RetailErrors.GroupNameTaken);
        var group = id == null ? db.Add(new CustomerGroup()).Entity : await Load(id.Value, ct);
        group.Update(input.Name, input.Note);
        await db.SaveChangesAsync(ct);
        return group.Id;
    }

    public async Task Delete(Guid id, CancellationToken ct)
    {
        if (await db.Set<RetailCustomer>().AnyAsync(c => c.GroupId == id, ct)) throw new BusinessException(RetailErrors.GroupInUse);
        db.Remove(await Load(id, ct));
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Products with their branch price and this group's price (null = not set).</summary>
    public async Task<List<SaleProductDto>> Prices(Guid id, string? q, CancellationToken ct)
    {
        await Load(id, ct);
        return await products.Search(id, q, ct);
    }

    public async Task SetPrices(Guid id, GroupPriceInput[] prices, CancellationToken ct)
    {
        var group = await db.Set<CustomerGroup>().Include(g => g.Prices).FirstOrDefaultAsync(g => g.Id == id, ct)
                    ?? throw new NotFoundException("nhóm khách", id);
        var ids = prices.Select(p => p.ProductId).Distinct().ToList();
        var known = await db.Set<Product>().Merchandise().CountAsync(p => ids.Contains(p.Id), ct);
        if (known != ids.Count) throw new BusinessException(RetailErrors.NotMerchandise);
        foreach (var price in prices) group.SetPrice(price.ProductId, price.Price);
        await db.SaveChangesAsync(ct);
    }

    private async Task<CustomerGroup> Load(Guid id, CancellationToken ct) =>
        await db.Set<CustomerGroup>().FirstOrDefaultAsync(g => g.Id == id, ct) ?? throw new NotFoundException("nhóm khách", id);
}
