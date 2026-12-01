using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace Cenvo.Tests.Integration;

/// <summary>Guests at a table order through its QR; the cashier approves before anything reaches the kitchen.</summary>
[Collection(ApiCollection.Name)]
public class ShopTableOrderTests(ApiFixture api)
{
    private static object Request(Guid latte, string? name = null) => new
    {
        clientRequestId = Guid.NewGuid(), customerName = name,
        lines = new[] { new { productId = latte, quantity = 1, note = (string?)null, toppings = Array.Empty<object>() } },
    };

    /// <summary>A table with no open bill in branch 1, with the secret of its QR.</summary>
    private async Task<(HttpClient Cashier, Guid Branch, Guid TableId, string Qr, Guid Latte)> Setup()
    {
        var cashier = await api.LoginAs("thungan1");
        var manager = await api.LoginAs("quanly1");
        await Seeded.EnsureShiftOpen(cashier);
        var table = await Seeded.FirstFreeTable(cashier);
        var qr = (await manager.Get("/api/cafe/tables/qr-codes")).Arr().First(t => t!.Id() == table.Id())!.Str("qrToken");
        var branch = (await api.Anonymous().Get("/api/shop/branches")).Arr()[0]!.Id();
        return (cashier, branch, table.Id(), qr, await Seeded.ProductId(cashier, "CF-LATTE"));
    }

    private static JsonNode InInbox(JsonNode inbox, string code) => inbox.Arr().First(o => o!.Str("code") == code)!;

    [Fact]
    public async Task Approved_items_join_the_table_bill_and_only_then_reach_the_kitchen()
    {
        var (cashier, branch, tableId, qr, latte) = await Setup();
        var bill = await cashier.Post("/api/cafe/orders", new { type = "DineIn", tableId });
        var blackCoffee = await Seeded.ProductId(cashier, "CF-DEN");
        await cashier.Post($"/api/cafe/orders/{bill.Id()}/lines", new { productId = blackCoffee, quantity = 1 }); // not sent yet

        var table = await api.Anonymous().Get($"/api/shop/branches/{branch}/tables/{qr}");
        var placed = await api.Anonymous().Post($"/api/shop/branches/{branch}/tables/{qr}/orders", Request(latte));
        var waiting = InInbox(await cashier.Get("/api/online-orders"), placed.Str("code"));
        var kitchenBefore = (await cashier.Get("/api/cafe/kitchen")).Arr().Where(t => t!.Str("orderId") == bill.Id().ToString()).ToList();

        await cashier.Post($"/api/online-orders/{waiting.Id()}/confirm");
        var kitchenAfter = (await cashier.Get("/api/cafe/kitchen")).Arr().Where(t => t!.Str("orderId") == bill.Id().ToString()).ToList();
        var after = await cashier.Get($"/api/cafe/orders/{bill.Id()}");
        var tracked = await api.Anonymous().Get($"/api/shop/branches/{branch}/orders/{placed.Str("trackingToken")}");

        Assert.Equal(table.Str("tableName"), waiting.Str("tableName"));
        Assert.Equal("Table", waiting.Str("channel"));
        Assert.Equal($"Khách {table.Str("tableName")}", waiting.Str("customerName"));
        Assert.Empty(kitchenBefore); // the guest's item waits for the cashier; the cashier's own item was not sent
        Assert.Equal("Latte nóng", Assert.Single(kitchenAfter)!.Str("name")); // only the approved item went to the kitchen
        Assert.Equal(bill.Str("code"), InInbox(await cashier.Get("/api/online-orders"), placed.Str("code")).Str("cafeOrderCode"));
        Assert.Equal(25000m + 45000m, after.Dec("total"));
        Assert.Equal("Preparing", tracked.Str("stage"));
        Assert.Single(tracked["lines"]!.AsArray()); // the guest sees what they ordered, not the table's bill
    }

    [Fact]
    public async Task Paying_the_table_replaces_its_qr_and_turns_down_requests_still_waiting()
    {
        var (cashier, branch, tableId, qr, latte) = await Setup();
        var first = await api.Anonymous().Post($"/api/shop/branches/{branch}/tables/{qr}/orders", Request(latte, "An"));
        await cashier.Post($"/api/online-orders/{InInbox(await cashier.Get("/api/online-orders"), first.Str("code")).Id()}/confirm");
        var late = await api.Anonymous().Post($"/api/shop/branches/{branch}/tables/{qr}/orders", Request(latte, "Bình"));
        var bill = (await cashier.Get("/api/cafe/areas")).Arr().SelectMany(a => a!["tables"]!.AsArray())
            .First(t => t!.Id() == tableId)!["openOrderId"]!.GetValue<Guid>();

        await cashier.Post($"/api/cafe/orders/{bill}/pay", new { payments = new[] { new { method = "Cash", amount = 100000 } } });

        var oldQr = await api.Anonymous().GetAsync($"/api/shop/branches/{branch}/tables/{qr}");
        var orderWithOldQr = await api.Anonymous().PostAsJsonAsync($"/api/shop/branches/{branch}/tables/{qr}/orders", Request(latte));
        var lateTracked = await api.Anonymous().Get($"/api/shop/branches/{branch}/orders/{late.Str("trackingToken")}");
        var manager = await api.LoginAs("quanly1");
        var newQr = (await manager.Get("/api/cafe/tables/qr-codes")).Arr().First(t => t!.Id() == tableId)!.Str("qrToken");

        Assert.Equal(HttpStatusCode.BadRequest, oldQr.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, orderWithOldQr.StatusCode);
        Assert.Equal("Rejected", lateTracked.Str("stage"));
        Assert.NotEqual(qr, newQr);
        await api.Anonymous().Get($"/api/shop/branches/{branch}/tables/{newQr}"); // the new QR works
    }

    [Fact]
    public async Task Cancelling_or_moving_the_table_bill_also_replaces_its_qr()
    {
        var (cashier, branch, tableId, qr, _) = await Setup();
        var manager = await api.LoginAs("quanly1");
        var bill = await cashier.Post("/api/cafe/orders", new { type = "DineIn", tableId });
        await cashier.Post($"/api/cafe/orders/{bill.Id()}/cancel", new { reason = "Khách đổi ý" });
        var afterCancel = (await manager.Get("/api/cafe/tables/qr-codes")).Arr().First(t => t!.Id() == tableId)!.Str("qrToken");

        var moved = await cashier.Post("/api/cafe/orders", new { type = "DineIn", tableId });
        await cashier.Post($"/api/cafe/orders/{moved.Id()}/lines", new { productId = await Seeded.ProductId(cashier, "CF-DEN"), quantity = 1 });
        var otherTable = await Seeded.FirstFreeTable(cashier);
        await cashier.Post($"/api/cafe/orders/{moved.Id()}/move", new { toTableId = otherTable.Id() });
        var afterMove = (await manager.Get("/api/cafe/tables/qr-codes")).Arr().First(t => t!.Id() == tableId)!.Str("qrToken");

        Assert.NotEqual(qr, afterCancel);
        Assert.NotEqual(afterCancel, afterMove);
        var oldQr = await api.Anonymous().GetAsync($"/api/shop/branches/{branch}/tables/{qr}");
        Assert.Equal(HttpStatusCode.BadRequest, oldQr.StatusCode);
    }

    [Fact]
    public async Task Table_qr_reveals_only_the_table_name_and_works_only_in_its_branch()
    {
        var (cashier, branch, tableId, qr, _) = await Setup();
        await cashier.Post("/api/cafe/orders", new { type = "DineIn", tableId });
        var otherBranch = (await api.Anonymous().Get("/api/shop/branches")).Arr()[1]!.Id();

        var table = await api.Anonymous().Get($"/api/shop/branches/{branch}/tables/{qr}");
        var elsewhere = await api.Anonymous().GetAsync($"/api/shop/branches/{otherBranch}/tables/{qr}");

        Assert.Equal(["tableName"], table.AsObject().Select(p => p.Key)); // nothing of the open bill
        Assert.Equal(HttpStatusCode.BadRequest, elsewhere.StatusCode);
    }

    [Fact]
    public async Task Only_a_manager_sees_or_replaces_table_qr_codes()
    {
        var (cashier, _, tableId, qr, _) = await Setup();
        var manager = await api.LoginAs("quanly1");

        var list = await cashier.GetAsync("/api/cafe/tables/qr-codes");
        var rotateByCashier = await cashier.PostAsJsonAsync($"/api/cafe/tables/{tableId}/rotate-qr", new { });
        var rotated = await manager.Post($"/api/cafe/tables/{tableId}/rotate-qr");

        Assert.Equal(HttpStatusCode.Forbidden, list.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, rotateByCashier.StatusCode);
        Assert.NotEqual(qr, rotated.Str("qrToken"));
    }
}
