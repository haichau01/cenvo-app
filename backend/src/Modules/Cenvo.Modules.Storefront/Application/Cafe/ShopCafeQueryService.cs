using Cenvo.Modules.Cafe.Domain;

namespace Cenvo.Modules.Storefront.Application.Cafe;

/// <summary>A drink, dish or topping on the customer menu, priced at the branch.</summary>
public record ShopMenuItemDto
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public required decimal Price { get; init; }
    public string? ImageUrl { get; init; }
    public string? CategoryName { get; init; }
    public required bool IsTopping { get; init; }
}

public record OrderableItem(PricedItem Item, bool IsTopping);

/// <summary>The café menu as customers see it. Runs with the branch chosen by the customer (branch price).</summary>
public class ShopCafeQueryService(AppDbContext db)
{
    /// <summary>Categories without a sort order (or no category at all) go last.</summary>
    private const int UncategorizedSort = 999;

    /// <summary>Items on sale at the counter (shown on the POS) and listed online, in menu order.</summary>
    public Task<List<ShopMenuItemDto>> Menu(CancellationToken ct) =>
        OnMenu()
            .OrderBy(row => row.Product.Category == null ? UncategorizedSort : row.Product.Category.SortOrder)
            .ThenBy(row => row.Settings == null ? CafeItem.DefaultSortOrder : row.Settings.SortOrder)
            .ThenBy(row => row.Product.Name)
            .Take(Limits.MaxListSize)
            .Select(row => new ShopMenuItemDto
            {
                Id = row.Product.Id,
                Name = row.Product.Name,
                Description = row.Product.Description,
                Price = row.Price,
                ImageUrl = row.Product.ImageUrl,
                CategoryName = row.Product.Category == null ? null : row.Product.Category.Name,
                IsTopping = row.Settings != null && row.Settings.IsTopping,
            })
            .ToListAsync(ct);

    /// <summary>Branch prices of the items a customer ordered, only those still on the online menu.</summary>
    public Task<Dictionary<Guid, OrderableItem>> Orderable(IReadOnlyCollection<Guid> productIds, CancellationToken ct) =>
        OnMenu()
            .Where(row => productIds.Contains(row.Product.Id))
            .Select(row => new OrderableItem(
                new PricedItem(row.Product.Id, row.Product.Name, row.Price), row.Settings != null && row.Settings.IsTopping))
            .ToDictionaryAsync(item => item.Item.ProductId, ct);

    /// <summary>Items on sale at the counter (shown on the POS) and listed online, at the branch price.</summary>
    private IQueryable<MenuRow> OnMenu()
    {
        var settings = db.Set<CafeItem>();
        return db.Set<Product>().AsNoTracking()
            .FinishedGoods()
            .ListedOnline()
            .WithSellingPrice(db)
            .Select(x => new MenuRow { Product = x.Product, Price = x.Price, Settings = settings.FirstOrDefault(s => s.ProductId == x.Product.Id) })
            .Where(row => row.Settings == null || row.Settings.ShowOnPos);
    }

    private class MenuRow
    {
        public required Product Product { get; init; }
        public decimal Price { get; init; }
        public CafeItem? Settings { get; init; }
    }
}
