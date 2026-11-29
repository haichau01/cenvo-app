using Cenvo.Infrastructure.Persistence;
using Cenvo.Modules.Catalog.Domain;
using Cenvo.Modules.Inventory.Application.Documents;
using Cenvo.Modules.Inventory.Domain;
using Cenvo.Modules.Organization.Domain;
using Cenvo.Modules.Retail.Domain;
using Microsoft.EntityFrameworkCore;

namespace Cenvo.Api.Seed;

/// <summary>
/// Appliance sample data: merchandise (two serial-tracked), customer groups with wholesale prices, one dealer with credit,
/// opening stock with serials. Runs once — skipped when any customer group exists.
/// </summary>
internal static class RetailSeed
{
    private static readonly (string Code, string Name, decimal Price, decimal Wholesale, bool HasSerial, int Warranty, int Units)[]
        Goods =
        [
            ("GD-NOICOM", "Nồi cơm điện 1.8L", 1290000, 1090000, true, 12, 3),
            ("GD-QUAT", "Quạt đứng 5 cánh", 650000, 560000, true, 12, 2),
            ("GD-BINH", "Bình giữ nhiệt 500ml", 180000, 140000, false, 0, 20),
        ];

    public static async Task Run(IServiceProvider sp, AppDbContext db, CurrentUser currentUser, CancellationToken ct)
    {
        if (await db.Set<CustomerGroup>().IgnoreQueryFilters().AnyAsync(ct)) return; // seed once, even if all were deleted
        var branches = await db.Set<Branch>().ToDictionaryAsync(b => b.Id, b => b.Code, ct);
        if (branches.Count == 0) return;

        var products = await SeedGoods(db, ct);
        SeedGroups(db, products);
        await db.SaveChangesAsync(ct);

        var documents = sp.GetRequiredService<StockDocumentService>();
        foreach (var warehouse in await db.Set<Warehouse>().Where(w => w.IsDefault).ToListAsync(ct))
        {
            currentUser.RunAs(SystemUser.ForBranch(warehouse.BranchId));
            await SeedOpeningStock(documents, warehouse.Id, branches[warehouse.BranchId], products, ct);
        }
    }

    private static async Task<Dictionary<string, Product>> SeedGoods(AppDbContext db, CancellationToken ct)
    {
        var piece = await db.Set<Unit>().FirstOrDefaultAsync(u => u.Name == "cái", ct) ?? db.Add(new Unit { Name = "cái" }).Entity;
        var category = db.Add(new Category { Name = "Gia dụng", Kind = ProductKind.Merchandise, SortOrder = 6 }).Entity;
        return Goods.ToDictionary(g => g.Code, g =>
        {
            var product = new Product
            {
                Code = g.Code, Name = g.Name, Kind = ProductKind.Merchandise, CategoryId = category.Id, BaseUnitId = piece.Id,
                DefaultPrice = g.Price, MinStock = 1, TrackStock = true,
            };
            product.SetSerialTracking(g.HasSerial, g.Warranty, hasStock: false);
            return db.Add(product).Entity;
        });
    }

    private static void SeedGroups(AppDbContext db, Dictionary<string, Product> products)
    {
        var retail = new CustomerGroup();
        retail.Update("Khách lẻ", "Giá bán chi nhánh");
        var wholesale = new CustomerGroup();
        wholesale.Update("Khách sỉ", "Mua từ 5 máy trở lên");
        foreach (var g in Goods) wholesale.SetPrice(products[g.Code].Id, g.Wholesale);
        var dealer = new CustomerGroup();
        dealer.Update("Đại lý", "Giá sỉ, được ghi nợ");
        foreach (var g in Goods) dealer.SetPrice(products[g.Code].Id, g.Wholesale);
        db.AddRange(retail, wholesale, dealer);

        var customer = new RetailCustomer();
        customer.Update("Cửa hàng Điện máy Minh Phát", "0909123456", dealer.Id, "12 Lê Lợi, Q.1", null, 20000000, null);
        db.Add(customer);
    }

    private static async Task SeedOpeningStock(StockDocumentService documents, Guid warehouseId, string branchCode,
        Dictionary<string, Product> products, CancellationToken ct)
    {
        var lines = Goods.Select(g => new StockDocumentLineInput(products[g.Code].Id, null, g.Units, g.Wholesale * 0.8m, null,
            g.HasSerial ? Enumerable.Range(1, g.Units).Select(i => $"{g.Code[3..]}-{branchCode}-{i:000}").ToArray() : null)).ToArray();
        var id = await documents.CreateDraft(new StockDocumentInput(
            StockDocumentType.OpeningBalance, warehouseId, null, null, null, "Tồn đầu kỳ hàng gia dụng", lines), ct);
        await documents.Post(id, ct);
    }
}
