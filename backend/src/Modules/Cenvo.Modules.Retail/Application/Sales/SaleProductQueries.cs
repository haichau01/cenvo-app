using Cenvo.Modules.Catalog.Application.Products;
using Cenvo.Modules.Catalog.Domain;

namespace Cenvo.Modules.Retail.Application.Sales;

/// <summary>Price rule of the appliance counter, written once: the group's price, else the branch selling price.</summary>
public static class SaleProductQueries
{
    public static IQueryable<Product> Merchandise(this IQueryable<Product> products) =>
        products.Where(p => p.Kind == ProductKind.Merchandise);

    public static IQueryable<SaleProductDto> WithGroupPrice(this IQueryable<Product> products, DbContext db, Guid? groupId) =>
        products.WithSellingPrice(db).Select(x => new SaleProductDto
        {
            Id = x.Product.Id, Code = x.Product.Code, Name = x.Product.Name, UnitName = x.Product.BaseUnit!.Name,
            HasSerial = x.Product.HasSerial, WarrantyMonths = x.Product.WarrantyMonths, BranchPrice = x.Price,
            GroupPrice = db.Set<GroupPrice>().Where(g => g.GroupId == groupId && g.ProductId == x.Product.Id)
                .Select(g => (decimal?)g.Price).FirstOrDefault(),
            Price = db.Set<GroupPrice>().Where(g => g.GroupId == groupId && g.ProductId == x.Product.Id)
                        .Select(g => (decimal?)g.Price).FirstOrDefault() ?? x.Price,
        });
}

public record SaleProductDto
{
    public required Guid Id { get; init; }
    public required string Code { get; init; }
    public required string Name { get; init; }
    public required string UnitName { get; init; }
    public required bool HasSerial { get; init; }
    public required int WarrantyMonths { get; init; }
    /// <summary>Branch selling price (khách lẻ).</summary>
    public required decimal BranchPrice { get; init; }
    /// <summary>The group's own price, when one is set.</summary>
    public decimal? GroupPrice { get; init; }
    /// <summary>Price for the chosen customer group (falls back to the branch price).</summary>
    public required decimal Price { get; init; }

    public SaleProduct ToSaleProduct() => new(Id, Code, Name, UnitName, Price, HasSerial, WarrantyMonths);
}

public class SaleProductQueryService(AppDbContext db)
{
    /// <summary>Sell screen: active merchandise with the price for <paramref name="groupId"/>.</summary>
    public Task<List<SaleProductDto>> Search(Guid? groupId, string? q, CancellationToken ct) =>
        db.Set<Product>().AsNoTracking().Merchandise().ActiveOnly().Matching(q)
            .OrderBy(p => p.Name)
            .Take(Limits.MaxListSize)
            .WithGroupPrice(db, groupId)
            .ToListAsync(ct);

    /// <summary>Products of an invoice being issued, keyed by id. Throws when one is not active merchandise.</summary>
    public async Task<Dictionary<Guid, SaleProduct>> ForSale(IEnumerable<Guid> productIds, Guid? groupId, CancellationToken ct)
    {
        var ids = productIds.Distinct().ToList();
        var products = await db.Set<Product>().AsNoTracking().Merchandise().ActiveOnly()
            .Where(p => ids.Contains(p.Id))
            .WithGroupPrice(db, groupId)
            .ToListAsync(ct);
        if (products.Count != ids.Count) throw new BusinessException(RetailErrors.NotMerchandise);
        return products.ToDictionary(p => p.Id, p => p.ToSaleProduct());
    }
}
