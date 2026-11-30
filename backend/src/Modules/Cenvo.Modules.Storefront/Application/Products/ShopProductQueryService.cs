using Cenvo.Modules.Inventory.Domain;

namespace Cenvo.Modules.Storefront.Application.Products;

/// <summary>Appliance on the shop: branch retail price and a stock status, never the quantity or cost.</summary>
public record ShopProductDto
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required decimal Price { get; init; }
    public string? ImageUrl { get; init; }
    public Guid? CategoryId { get; init; }
    public string? CategoryName { get; init; }
    public required int WarrantyMonths { get; init; }
    public required ShopStock Stock { get; init; }
}

public record ShopProductDetailDto : ShopProductDto
{
    public string? Description { get; init; }
}

public record ShopCategoryDto(Guid Id, string Name);

/// <summary>Appliance catalog as customers see it. Runs with the branch chosen by the customer (price, stock).</summary>
public class ShopProductQueryService(AppDbContext db)
{
    /// <summary>A shop page shows at most this many products; search or a category narrows it down.</summary>
    public const int PageSize = 200;

    public async Task<List<ShopProductDto>> List(Guid? categoryId, string? search, CancellationToken ct)
    {
        var rows = await Listed()
            .Where(p => categoryId == null || p.CategoryId == categoryId)
            .Matching(search)
            .OrderBy(p => p.Name)
            .Take(PageSize)
            .WithSellingPrice(db)
            .Select(x => new ProductRow
            {
                Product = new ShopProductDto
                {
                    Id = x.Product.Id, Name = x.Product.Name, Price = x.Price, ImageUrl = x.Product.ImageUrl,
                    CategoryId = x.Product.CategoryId, CategoryName = x.Product.Category!.Name,
                    WarrantyMonths = x.Product.WarrantyMonths, Stock = ShopStock.InStock,
                },
                TrackStock = x.Product.TrackStock,
                MinStock = x.Product.MinStock,
                OnHand = db.Set<StockBalance>().Where(b => b.ProductId == x.Product.Id).Sum(b => b.Quantity),
            })
            .ToListAsync(ct);
        return rows.Select(r => r.Product with { Stock = StockAvailability.Of(r.TrackStock, r.OnHand, r.MinStock) }).ToList();
    }

    public async Task<ShopProductDetailDto> Get(Guid id, CancellationToken ct)
    {
        var row = await Listed()
            .Where(p => p.Id == id)
            .WithSellingPrice(db)
            .Select(x => new DetailRow
            {
                Product = new ShopProductDetailDto
                {
                    Id = x.Product.Id, Name = x.Product.Name, Price = x.Price, ImageUrl = x.Product.ImageUrl,
                    CategoryId = x.Product.CategoryId, CategoryName = x.Product.Category!.Name,
                    WarrantyMonths = x.Product.WarrantyMonths, Stock = ShopStock.InStock, Description = x.Product.Description,
                },
                TrackStock = x.Product.TrackStock,
                MinStock = x.Product.MinStock,
                OnHand = db.Set<StockBalance>().Where(b => b.ProductId == x.Product.Id).Sum(b => b.Quantity),
            })
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException("sản phẩm", id);
        return row.Product with { Stock = StockAvailability.Of(row.TrackStock, row.OnHand, row.MinStock) };
    }

    /// <summary>Categories that have at least one appliance on the shop, in their sort order.</summary>
    public Task<List<ShopCategoryDto>> Categories(CancellationToken ct)
    {
        var listed = Listed();
        return db.Set<Category>().AsNoTracking()
            .Where(c => c.Kind == ProductKind.Merchandise && listed.Any(p => p.CategoryId == c.Id))
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
            .Take(Limits.MaxListSize)
            .Select(c => new ShopCategoryDto(c.Id, c.Name))
            .ToListAsync(ct);
    }

    /// <summary>Appliances on sale and listed online.</summary>
    private IQueryable<Product> Listed() =>
        db.Set<Product>().AsNoTracking().Where(p => p.Kind == ProductKind.Merchandise).ListedOnline();

    /// <summary>Stock is turned into a status in memory: the pure rule lives in <see cref="StockAvailability"/>.</summary>
    private class ProductRow
    {
        public required ShopProductDto Product { get; init; }
        public bool TrackStock { get; init; }
        public decimal MinStock { get; init; }
        public decimal OnHand { get; init; }
    }

    private class DetailRow
    {
        public required ShopProductDetailDto Product { get; init; }
        public bool TrackStock { get; init; }
        public decimal MinStock { get; init; }
        public decimal OnHand { get; init; }
    }
}
