using System.Net;
using System.Net.Http.Json;

namespace Cenvo.Tests.Integration;

[Collection(ApiCollection.Name)]
public class RetailFlowTests(ApiFixture api)
{
    private static string NewSerial() => "T" + Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();

    /// <summary>Receives serial-tracked units into the client's default warehouse; returns the serials.</summary>
    private static async Task<string[]> ReceiveSerials(HttpClient keeper, Guid productId, int count, Guid? supplierId = null,
        decimal unitPrice = 900000)
    {
        var serials = Enumerable.Range(0, count).Select(_ => NewSerial()).ToArray();
        var id = (await keeper.Post("/api/inventory/documents", new
        {
            type = "PurchaseReceipt", warehouseId = await Seeded.DefaultWarehouseId(keeper), supplierId,
            lines = new[] { new { productId, unitId = (Guid?)null, quantity = count, unitPrice, serials } },
        })).GetValue<Guid>();
        await keeper.Post($"/api/inventory/documents/{id}/post");
        return serials;
    }

    private static async Task<string> SerialStatus(HttpClient c, Guid productId, string serial) =>
        (await c.Get($"/api/inventory/serials?productId={productId}&q={serial}")).Arr().Single()!.Str("status");

    [Fact]
    public async Task Selling_and_returning_serial_goods_moves_stock_serials_and_money()
    {
        var keeper = await api.LoginAs("thukho1");
        var cashier = await api.LoginAs("thungan1");
        var manager = await api.LoginAs("quanly1");
        var cooker = await Seeded.ProductId(keeper, "GD-NOICOM");
        var serials = await ReceiveSerials(keeper, cooker, 2);
        var before = await Seeded.OnHand(keeper, "GD-NOICOM");

        var invoiceId = (await cashier.Post("/api/retail/invoices", new
        {
            lines = new[] { new { productId = cooker, quantity = 1, serials = new[] { serials[0].ToLowerInvariant() } } },
            discount = 0, payments = new[] { new { fund = "Cash", amount = 1290000 } },
        })).GetValue<Guid>();

        Assert.Equal(before - 1, await Seeded.OnHand(keeper, "GD-NOICOM"));
        Assert.Equal("Sold", await SerialStatus(keeper, cooker, serials[0]));
        var invoice = await cashier.Get($"/api/retail/invoices/{invoiceId}");
        Assert.Equal(0, invoice["header"]!.Dec("due"));
        Assert.Equal(12, invoice["lines"]![0]!["warrantyMonths"]!.GetValue<int>());
        var lineId = invoice["lines"]![0]!.Id();

        // Selling the same unit again is refused.
        var again = await cashier.PostAsJsonAsync("/api/retail/invoices", new
        {
            lines = new[] { new { productId = cooker, quantity = 1, serials = new[] { serials[0] } } },
            discount = 0, payments = new[] { new { fund = "Cash", amount = 1290000 } },
        });
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);

        var warranty = await cashier.Get($"/api/retail/warranty/lookup?q={serials[0]}");
        Assert.True(warranty.Arr().Single()!["inWarranty"]!.GetValue<bool>());

        var byCashier = await cashier.PostAsJsonAsync("/api/retail/returns", new { invoiceId, reason = "x", lines = Array.Empty<object>() });
        Assert.Equal(HttpStatusCode.Forbidden, byCashier.StatusCode); // money leaves the till → managers only
        var returnId = (await manager.Post("/api/retail/returns", new
        {
            invoiceId, reason = "Khách đổi ý", lines = new[] { new { invoiceLineId = lineId, quantity = 1, serials = new[] { serials[0] } } },
        })).GetValue<Guid>();
        Assert.Equal(before, await Seeded.OnHand(keeper, "GD-NOICOM"));
        Assert.Equal("InStock", await SerialStatus(keeper, cooker, serials[0]));
        invoice = await cashier.Get($"/api/retail/invoices/{invoiceId}");
        Assert.Equal(1290000, invoice["header"]!.Dec("returned"));
        Assert.Equal(0, invoice["header"]!.Dec("paid")); // fully refunded

        await manager.Post($"/api/retail/returns/{returnId}/cancel", new { reason = "Trả nhầm" });
        Assert.Equal("Sold", await SerialStatus(keeper, cooker, serials[0]));
        Assert.Equal(1290000, (await cashier.Get($"/api/retail/invoices/{invoiceId}"))["header"]!.Dec("paid"));
    }

    [Fact]
    public async Task Debt_sale_respects_credit_limit_and_collection_pays_oldest_first()
    {
        var cashier = await api.LoginAs("thungan1");
        var manager = await api.LoginAs("quanly1");
        var bottle = await Seeded.ProductId(cashier, "GD-BINH");
        var phone = "09" + Random.Shared.Next(10000000, 99999999);
        var customerId = (await manager.Post("/api/retail/customers", new
        {
            name = "Khách thử nợ", phone, creditLimit = 500000,
        })).GetValue<Guid>();

        object Sale(int quantity, decimal paid) => new
        {
            customerId, discount = 0,
            lines = new[] { new { productId = bottle, quantity } },
            payments = paid == 0 ? Array.Empty<object>() : new object[] { new { fund = "Bank", amount = paid } },
        };
        var first = (await cashier.Post("/api/retail/invoices", Sale(3, 100000))).GetValue<Guid>(); // owes 440.000
        var over = await cashier.PostAsJsonAsync("/api/retail/invoices", Sale(1, 0)); // would owe 620.000
        Assert.Equal(HttpStatusCode.BadRequest, over.StatusCode);
        var second = (await cashier.Post("/api/retail/invoices", Sale(1, 120000))).GetValue<Guid>(); // owes 60.000 more

        Assert.Equal(500000, (await cashier.Get($"/api/retail/customers/{customerId}")).Dec("debt"));
        await cashier.Post("/api/retail/collections", new { customerId, fund = "Cash", amount = 450000 });
        Assert.Equal(0, (await cashier.Get($"/api/retail/invoices/{first}"))["header"]!.Dec("due"));
        Assert.Equal(50000, (await cashier.Get($"/api/retail/invoices/{second}"))["header"]!.Dec("due"));

        var cancel = await manager.PostAsJsonAsync($"/api/retail/invoices/{first}/cancel", new { reason = "Nhập sai" });
        Assert.Equal(HttpStatusCode.BadRequest, cancel.StatusCode); // paid off by a collection
    }

    [Fact]
    public async Task Price_change_needs_a_manager_account()
    {
        var cashier = await api.LoginAs("thungan1");
        var bottle = await Seeded.ProductId(cashier, "GD-BINH");
        object Sale(object? approval) => new
        {
            discount = 0, approval,
            lines = new[] { new { productId = bottle, quantity = 1, unitPrice = 150000 } },
            payments = new[] { new { fund = "Cash", amount = 150000 } },
        };

        Assert.Equal(HttpStatusCode.BadRequest, (await cashier.PostAsJsonAsync("/api/retail/invoices", Sale(null))).StatusCode);
        var id = (await cashier.Post("/api/retail/invoices", Sale(new { userName = "quanly1", password = "123456" }))).GetValue<Guid>();
        Assert.Equal(150000, (await cashier.Get($"/api/retail/invoices/{id}"))["header"]!.Dec("total"));
    }

    [Fact]
    public async Task Cancelling_an_invoice_puts_goods_and_serials_back()
    {
        var keeper = await api.LoginAs("thukho1");
        var manager = await api.LoginAs("quanly1");
        var fan = await Seeded.ProductId(keeper, "GD-QUAT");
        var serials = await ReceiveSerials(keeper, fan, 1);
        var before = await Seeded.OnHand(keeper, "GD-QUAT");

        var id = (await manager.Post("/api/retail/invoices", new
        {
            lines = new[] { new { productId = fan, quantity = 1, serials } },
            discount = 0, payments = new[] { new { fund = "Cash", amount = 650000 } },
        })).GetValue<Guid>();
        await manager.Post($"/api/retail/invoices/{id}/cancel", new { reason = "Khách không lấy" });

        Assert.Equal(before, await Seeded.OnHand(keeper, "GD-QUAT"));
        Assert.Equal("InStock", await SerialStatus(keeper, fan, serials[0]));
        var detail = await manager.Get($"/api/retail/invoices/{id}");
        Assert.Equal("Cancelled", detail["header"]!.Str("status"));
        Assert.Empty(detail["payments"]!.AsArray());
    }

    [Fact]
    public async Task Serial_cannot_be_received_twice_and_receipt_with_sold_unit_cannot_be_cancelled()
    {
        var keeper = await api.LoginAs("thukho1");
        var manager = await api.LoginAs("quanly1");
        var fan = await Seeded.ProductId(keeper, "GD-QUAT");
        var wh = await Seeded.DefaultWarehouseId(keeper);
        var serials = await ReceiveSerials(keeper, fan, 1);

        var dup = (await keeper.Post("/api/inventory/documents", new
        {
            type = "PurchaseReceipt", warehouseId = wh,
            lines = new[] { new { productId = fan, unitId = (Guid?)null, quantity = 1, unitPrice = 1000, serials } },
        })).GetValue<Guid>();
        Assert.Equal(HttpStatusCode.BadRequest, (await keeper.PostAsJsonAsync($"/api/inventory/documents/{dup}/post", new { })).StatusCode);

        var wrongCount = await keeper.PostAsJsonAsync("/api/inventory/documents", new
        {
            type = "PurchaseReceipt", warehouseId = wh,
            lines = new[] { new { productId = fan, unitId = (Guid?)null, quantity = 2, unitPrice = 1000, serials = new[] { NewSerial() } } },
        });
        Assert.Equal(HttpStatusCode.BadRequest, wrongCount.StatusCode);

        await manager.Post("/api/retail/invoices", new
        {
            lines = new[] { new { productId = fan, quantity = 1, serials } },
            discount = 0, payments = new[] { new { fund = "Cash", amount = 650000 } },
        });
        var receipt = (await keeper.Get("/api/inventory/documents?type=PurchaseReceipt")).Arr()
            .First(d => d!.Str("status") == "Posted")!.Id(); // newest posted receipt = the one holding the sold serial
        var detail = await keeper.Get($"/api/inventory/documents/{receipt}");
        Assert.Contains(serials[0], detail["lines"]!.AsArray().SelectMany(l => l!["serials"]!.AsArray().Select(s => s!.GetValue<string>())));
        var cancel = await manager.PostAsJsonAsync($"/api/inventory/documents/{receipt}/cancel", new { reason = "Nhập nhầm" });
        Assert.Equal(HttpStatusCode.BadRequest, cancel.StatusCode);
    }

    [Fact]
    public async Task Supplier_payable_follows_purchase_receipts_and_payments()
    {
        var keeper = await api.LoginAs("thukho1");
        var manager = await api.LoginAs("quanly1");
        var supplierId = (await keeper.Get("/api/inventory/suppliers")).Arr().First(s => s!.Str("code") == "NCC-001")!.Id();
        var bottle = await Seeded.ProductId(keeper, "GD-BINH");

        async Task<decimal> Owed() =>
            (await manager.Get("/api/retail/payables")).Arr().FirstOrDefault(p => p!.Id("supplierId") == supplierId)?.Dec("balance") ?? 0;
        var before = await Owed();
        var doc = (await keeper.Post("/api/inventory/documents", new
        {
            type = "PurchaseReceipt", warehouseId = await Seeded.DefaultWarehouseId(keeper), supplierId,
            lines = new[] { new { productId = bottle, unitId = (Guid?)null, quantity = 10, unitPrice = 100000 } },
        })).GetValue<Guid>();
        await keeper.Post($"/api/inventory/documents/{doc}/post");
        Assert.Equal(before + 1000000, await Owed());

        await manager.Post("/api/retail/cashbook", new { fund = "Bank", direction = "In", amount = 2000000, note = "Nộp vốn" });
        await manager.Post("/api/retail/supplier-payments", new { supplierId, fund = "Bank", amount = 400000 });
        Assert.Equal(before + 600000, await Owed());
        var tooMuch = await manager.PostAsJsonAsync("/api/retail/supplier-payments",
            new { supplierId, fund = "Bank", amount = before + 600001 });
        Assert.Equal(HttpStatusCode.BadRequest, tooMuch.StatusCode);
    }

    [Fact]
    public async Task Other_branch_cannot_see_the_invoice()
    {
        var cashier = await api.LoginAs("thungan1");
        var otherManager = await api.LoginAs("quanly2");
        var bottle = await Seeded.ProductId(cashier, "GD-BINH");
        var id = (await cashier.Post("/api/retail/invoices", new
        {
            lines = new[] { new { productId = bottle, quantity = 1 } },
            discount = 0, payments = new[] { new { fund = "Cash", amount = 180000 } },
        })).GetValue<Guid>();

        Assert.Equal(HttpStatusCode.NotFound, (await otherManager.GetAsync($"/api/retail/invoices/{id}")).StatusCode);
        Assert.DoesNotContain((await otherManager.Get("/api/retail/invoices")).Arr(), i => i!.Id() == id);
    }
}

[Collection(ApiCollection.Name)]
public class RetailReadModelTests(ApiFixture api)
{
    [Fact]
    public async Task Group_price_applies_to_the_sell_screen()
    {
        var manager = await api.LoginAs("quanly1");
        var bottle = await Seeded.ProductId(manager, "GD-BINH");
        var groupId = (await manager.Post("/api/retail/groups", new { name = "Nhóm thử " + Guid.NewGuid().ToString("N")[..6] })).GetValue<Guid>();
        await manager.Put($"/api/retail/groups/{groupId}/prices", new[] { new { productId = bottle, price = 123000 } });

        var priced = (await manager.Get($"/api/retail/products?groupId={groupId}&q=GD-BINH")).Arr().Single()!;
        Assert.Equal(123000, priced.Dec("price"));
        Assert.Equal(123000, (await manager.Get($"/api/retail/groups/{groupId}/prices?q=GD-BINH")).Arr().Single()!.Dec("groupPrice"));
        Assert.Equal(180000, (await manager.Get("/api/retail/products?q=GD-BINH")).Arr().Single()!.Dec("price"));
    }

    [Fact]
    public async Task Cashbook_receivables_and_warranty_claims_read_back()
    {
        var cashier = await api.LoginAs("thungan1");
        var manager = await api.LoginAs("quanly1");
        var bottle = await Seeded.ProductId(cashier, "GD-BINH");
        var customer = (await cashier.Get("/api/retail/customers?q=Minh Phát")).Arr().Single()!.Id();
        var invoiceId = (await cashier.Post("/api/retail/invoices", new
        {
            customerId = customer, discount = 0, lines = new[] { new { productId = bottle, quantity = 2 } },
            payments = new[] { new { fund = "Cash", amount = 100000 } },
        })).GetValue<Guid>();

        Assert.Contains((await cashier.Get("/api/retail/receivables")).Arr(), r => r!.Id("customerId") == customer);
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).ToString("yyyy-MM-dd");
        var book = await manager.Get($"/api/retail/cashbook?from={today}&to={today}");
        var cash = book["funds"]!.AsArray().Single(f => f!.Str("fund") == "Cash")!;
        Assert.True(cash.Dec("in") >= 100000);
        Assert.Contains(book["entries"]!.AsArray(), e => e!.Str("refType") == "RetailInvoice" && e.Id("refId") == invoiceId);

        var lineId = (await cashier.Get($"/api/retail/invoices/{invoiceId}"))["lines"]![0]!.Id();
        var claimId = (await cashier.Post("/api/retail/warranty/claims", new { invoiceLineId = lineId, problem = "Nắp không kín" })).GetValue<Guid>();
        await cashier.Post($"/api/retail/warranty/claims/{claimId}/ready", new { resolution = "Thay ron nắp" });
        var open = await cashier.Get("/api/retail/warranty/claims");
        var claim = open.Arr().Single(c => c!.Id() == claimId)!;
        Assert.Equal("Ready", claim.Str("status"));
        Assert.False(claim["inWarranty"]!.GetValue<bool>()); // the bottle has no warranty: taken in as a paid repair
        await cashier.Post($"/api/retail/warranty/claims/{claimId}/returned");
        Assert.DoesNotContain((await cashier.Get("/api/retail/warranty/claims")).Arr(), c => c!.Id() == claimId);
    }
}
