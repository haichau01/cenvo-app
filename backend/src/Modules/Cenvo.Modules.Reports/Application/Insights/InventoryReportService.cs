using Cenvo.Modules.Catalog.Domain;
using Cenvo.Modules.Inventory.Application.Stock;
using Cenvo.Modules.Inventory.Domain;

namespace Cenvo.Modules.Reports.Application.Insights;

public record StockValueRow
{
    public required string Name { get; init; }
    /// <summary>Products with stock on hand.</summary>
    public required int Products { get; init; }
    public required decimal Value { get; init; }
}

public record SlowItemDto
{
    public required string WarehouseName { get; init; }
    public required string ProductCode { get; init; }
    public required string ProductName { get; init; }
    public required string UnitName { get; init; }
    public required decimal Quantity { get; init; }
    public required decimal Value { get; init; }
    /// <summary>Last time any of it left this warehouse (sale, issue, transfer); null = never.</summary>
    public DateTime? LastOutAt { get; init; }
}

public record InventoryReport(decimal TotalValue, List<StockValueRow> ByWarehouse, List<StockValueRow> ByCategory, int BelowMinimum,
    int SlowDays, List<SlowItemDto> SlowMoving);

/// <summary>Stock value at average cost, items below minimum, and stock that has not moved out for a while.</summary>
public class InventoryReportService(AppDbContext db, StockQueryService stock)
{
    public const int DefaultSlowDays = 60;
    public const string NoCategory = "Chưa phân nhóm";
    private const int SlowListSize = 50;

    public async Task<InventoryReport> Overview(int? slowDays, CancellationToken ct)
    {
        var days = Math.Clamp(slowDays ?? DefaultSlowDays, 1, ReportPeriod.MaxDays);
        var byWarehouse = await ByWarehouse(ct);
        return new InventoryReport(
            TotalValue: byWarehouse.Sum(w => w.Value),
            ByWarehouse: byWarehouse,
            ByCategory: await ByCategory(ct),
            BelowMinimum: (await stock.LowStock(ct)).Count,
            SlowDays: days,
            SlowMoving: await SlowMoving(VnTime.StartOfDayUtc(VnTime.Today.AddDays(-days)), ct));
    }

    private IQueryable<StockBalance> OnHand => db.Set<StockBalance>().AsNoTracking().Where(b => b.Quantity > 0);

    private Task<List<StockValueRow>> ByWarehouse(CancellationToken ct) =>
        (from balance in OnHand
         join warehouse in db.Set<Warehouse>() on balance.WarehouseId equals warehouse.Id
         group balance by warehouse.Name into g
         orderby g.Key
         select new StockValueRow { Name = g.Key, Products = g.Count(), Value = Math.Round(g.Sum(b => b.Quantity * b.AverageCost), 0) })
        .ToListAsync(ct);

    /// <summary>Grouped by category id in SQL; names come from a separate lookup (a deleted product counts as uncategorised).</summary>
    private async Task<List<StockValueRow>> ByCategory(CancellationToken ct)
    {
        var rows = await (
                from balance in OnHand
                join product in db.Set<Product>() on balance.ProductId equals product.Id into products
                from product in products.DefaultIfEmpty()
                group balance by product == null ? null : product.CategoryId into g
                select new { CategoryId = g.Key, Products = g.Count(), Value = g.Sum(b => b.Quantity * b.AverageCost) })
            .ToListAsync(ct);

        var ids = rows.Where(r => r.CategoryId != null).Select(r => r.CategoryId!.Value).ToList();
        // Categories are chain-wide (no branch filter); IgnoreQueryFilters only keeps deleted categories' names.
        var names = await db.Set<Category>().IgnoreQueryFilters().AsNoTracking()
            .Where(c => ids.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Name, ct);

        return rows
            .GroupBy(r => r.CategoryId is { } id ? names.GetValueOrDefault(id, NoCategory) : NoCategory)
            .Select(g => new StockValueRow { Name = g.Key, Products = g.Sum(r => r.Products), Value = Math.Round(g.Sum(r => r.Value), 0) })
            .OrderByDescending(r => r.Value)
            .ToList();
    }

    /// <summary>Stock on hand with no outgoing movement since <paramref name="sinceUtc"/>, most valuable first.</summary>
    private Task<List<SlowItemDto>> SlowMoving(DateTime sinceUtc, CancellationToken ct) =>
        (from balance in OnHand
         join warehouse in db.Set<Warehouse>() on balance.WarehouseId equals warehouse.Id
         join product in db.Set<Product>() on balance.ProductId equals product.Id
         let lastOut = db.Set<StockMovement>()
             .Where(m => m.WarehouseId == balance.WarehouseId && m.ProductId == balance.ProductId && m.Quantity < 0 && !m.IsReversal)
             .Max(m => (DateTime?)m.Date)
         where lastOut == null || lastOut < sinceUtc
         orderby balance.Quantity * balance.AverageCost descending
         select new SlowItemDto
         {
             WarehouseName = warehouse.Name, ProductCode = product.Code, ProductName = product.Name,
             UnitName = product.BaseUnit!.Name, Quantity = balance.Quantity,
             Value = Math.Round(balance.Quantity * balance.AverageCost, 0), LastOutAt = lastOut,
         })
        .Take(SlowListSize)
        .ToListAsync(ct);
}
