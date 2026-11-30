using Cenvo.Infrastructure.Persistence;
using Cenvo.Modules.Catalog.Domain;
using Cenvo.Modules.Inventory.Application.Documents;
using Cenvo.Modules.Inventory.Domain;
using Cenvo.Modules.Organization.Domain;
using Cenvo.Modules.Retail.Domain;
using Microsoft.EntityFrameworkCore;

namespace Cenvo.Api.Seed;

/// <summary>
/// Appliance sample data: merchandise (some serial-tracked), customer groups with wholesale prices, one dealer with credit,
/// opening stock with serials. Groups and the dealer are seeded once; goods are added by code, so goods appended to the list
/// later reach an existing database on the next start (with their wholesale prices and opening stock).
/// </summary>
internal static class RetailSeed
{
    private const string WholesaleGroup = "Khách sỉ";
    private const string DealerGroup = "Đại lý";

    private sealed record Good(
        string Code, string Name, string Unit, decimal Price, decimal Wholesale, bool HasSerial, int Warranty, int Units);

    private static readonly Good[] Goods =
    [
        new("GD-NOICOM", "Nồi cơm điện 1.8L", "cái", 1290000, 1090000, true, 12, 3),
        new("GD-QUAT", "Quạt đứng 5 cánh", "cái", 650000, 560000, true, 12, 2),
        new("GD-BINH", "Bình giữ nhiệt 500ml", "cái", 180000, 140000, false, 0, 20),
        new("GD-AM", "Ấm siêu tốc 1.8L", "cái", 320000, 270000, true, 12, 4),
        new("GD-BANUI", "Bàn ủi hơi nước", "cái", 450000, 380000, true, 24, 3),
        new("GD-DEN9W", "Bóng đèn LED 9W", "cái", 35000, 28000, false, 12, 100),
        new("GD-DEN18W", "Bóng đèn LED 18W", "cái", 55000, 45000, false, 12, 60),
        new("GD-TUYP", "Bộ đèn tuýp LED 1.2m", "bộ", 120000, 95000, false, 12, 30),
        new("GD-DAY15", "Dây điện đôi 2x1.5mm", "mét", 9000, 7500, false, 0, 500),
        new("GD-DAY25", "Dây điện đôi 2x2.5mm", "mét", 14000, 11500, false, 0, 300),
        new("GD-OCAM", "Ổ cắm kéo dài 4 lỗ 3m", "cái", 150000, 120000, false, 6, 40),
        new("GD-CONGTAC", "Công tắc đôi âm tường", "cái", 45000, 36000, false, 0, 50),
        new("GD-CB32", "Cầu dao CB 2P 32A", "cái", 160000, 130000, false, 12, 25),
        new("GD-BANGKEO", "Băng keo điện", "cuộn", 8000, 6000, false, 0, 200),
    ];

    public static async Task Run(IServiceProvider sp, AppDbContext db, CurrentUser currentUser, CancellationToken ct)
    {
        var branches = await db.Set<Branch>().ToDictionaryAsync(b => b.Id, b => b.Code, ct);
        if (branches.Count == 0) return;

        var codes = Goods.Select(g => g.Code).ToArray();
        // IgnoreQueryFilters: include soft-deleted products so goods a manager removed are not seeded again (catalog is chain-wide).
        var existing = await db.Set<Product>().IgnoreQueryFilters().Where(p => codes.Contains(p.Code)).Select(p => p.Code).ToListAsync(ct);
        var missing = Goods.Where(g => !existing.Contains(g.Code)).ToArray();
        var products = await SeedGoods(db, missing, ct);
        await SeedGroups(db, missing, products, ct);
        await db.SaveChangesAsync(ct);
        if (missing.Length == 0) return;

        var documents = sp.GetRequiredService<StockDocumentService>();
        foreach (var warehouse in await db.Set<Warehouse>().Where(w => w.IsDefault).ToListAsync(ct))
        {
            currentUser.RunAs(SystemUser.ForBranch(warehouse.BranchId));
            await SeedOpeningStock(documents, warehouse.Id, branches[warehouse.BranchId], missing, products, ct);
        }
    }

    private static async Task<Dictionary<string, Product>> SeedGoods(AppDbContext db, Good[] goods, CancellationToken ct)
    {
        if (goods.Length == 0) return [];
        var category = await db.Set<Category>().FirstOrDefaultAsync(c => c.Name == "Gia dụng", ct)
            ?? db.Add(new Category { Name = "Gia dụng", Kind = ProductKind.Merchandise, SortOrder = 6 }).Entity;
        var units = new Dictionary<string, Unit>();
        foreach (var name in goods.Select(g => g.Unit).Distinct())
            units[name] = await db.Set<Unit>().FirstOrDefaultAsync(u => u.Name == name, ct) ?? db.Add(new Unit { Name = name }).Entity;

        return goods.ToDictionary(g => g.Code, g =>
        {
            var product = new Product
            {
                Code = g.Code, Name = g.Name, Kind = ProductKind.Merchandise, CategoryId = category.Id, BaseUnitId = units[g.Unit].Id,
                DefaultPrice = g.Price, MinStock = 1, TrackStock = true,
            };
            product.SetSerialTracking(g.HasSerial, g.Warranty, hasStock: false);
            return db.Add(product).Entity;
        });
    }

    /// <summary>First run creates the groups and the dealer; later runs only add wholesale prices of the new goods.</summary>
    private static async Task SeedGroups(AppDbContext db, Good[] goods, Dictionary<string, Product> products, CancellationToken ct)
    {
        // IgnoreQueryFilters: groups are chain-wide; a deleted group still means "already seeded".
        if (await db.Set<CustomerGroup>().IgnoreQueryFilters().AnyAsync(ct))
        {
            var groups = await db.Set<CustomerGroup>().Include(g => g.Prices)
                .Where(g => g.Name == WholesaleGroup || g.Name == DealerGroup).ToListAsync(ct);
            foreach (var group in groups) SetWholesale(group, goods, products);
            return;
        }

        var retail = new CustomerGroup();
        retail.Update("Khách lẻ", "Giá bán chi nhánh");
        var wholesale = new CustomerGroup();
        wholesale.Update(WholesaleGroup, "Mua từ 5 máy trở lên");
        var dealer = new CustomerGroup();
        dealer.Update(DealerGroup, "Giá sỉ, được ghi nợ");
        SetWholesale(wholesale, goods, products);
        SetWholesale(dealer, goods, products);
        db.AddRange(retail, wholesale, dealer);

        var customer = new RetailCustomer();
        customer.Update("Cửa hàng Điện máy Minh Phát", "0909123456", dealer.Id, "12 Lê Lợi, Q.1", null, 20000000, null);
        db.Add(customer);
    }

    private static void SetWholesale(CustomerGroup group, Good[] goods, Dictionary<string, Product> products)
    {
        foreach (var g in goods) group.SetPrice(products[g.Code].Id, g.Wholesale);
    }

    private static async Task SeedOpeningStock(StockDocumentService documents, Guid warehouseId, string branchCode, Good[] goods,
        Dictionary<string, Product> products, CancellationToken ct)
    {
        var lines = goods.Select(g => new StockDocumentLineInput(products[g.Code].Id, null, g.Units, g.Wholesale * 0.8m, null,
            g.HasSerial ? Enumerable.Range(1, g.Units).Select(i => $"{g.Code[3..]}-{branchCode}-{i:000}").ToArray() : null)).ToArray();
        var id = await documents.CreateDraft(new StockDocumentInput(
            StockDocumentType.OpeningBalance, warehouseId, null, null, null, "Tồn đầu kỳ hàng gia dụng", lines), ct);
        await documents.Post(id, ct);
    }
}
