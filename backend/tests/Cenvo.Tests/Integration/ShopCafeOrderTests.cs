using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace Cenvo.Tests.Integration;

[Collection(ApiCollection.Name)]
public class ShopCafeOrderTests(ApiFixture api)
{
    private async Task<Guid> FirstBranch() => (await api.Anonymous().Get("/api/shop/branches")).Arr()[0]!.Id();

    private static object Order(Guid latte, Guid? topping = null, string payment = "AtCounter", string phone = "0901234567",
        Guid? requestId = null) => new
    {
        clientRequestId = requestId ?? Guid.NewGuid(), customerName = "  An  ", phone, note = "Lấy lúc 9h", payment,
        lines = new[]
        {
            new { productId = latte, quantity = 2, note = "Ít đá",
                  toppings = topping == null ? Array.Empty<object>() : [new { productId = topping, quantity = 1 }] },
        },
    };

    private async Task<(HttpClient Cashier, Guid Branch, Guid Latte, Guid Shot)> Setup()
    {
        var cashier = await api.LoginAs("thungan1"); // first branch
        return (cashier, await FirstBranch(), await Seeded.ProductId(cashier, "CF-LATTE"), await Seeded.ProductId(cashier, "TOP-SHOT"));
    }

    private async Task<JsonNode> Place(Guid branch, object order) =>
        await api.Anonymous().Post($"/api/shop/branches/{branch}/cafe-orders", order);

    private static JsonNode InInbox(JsonNode inbox, string code) => inbox.Arr().First(o => o!.Str("code") == code)!;

    [Fact]
    public async Task Pay_at_counter_order_reaches_the_kitchen_once_the_cashier_accepts_it()
    {
        var (cashier, branch, latte, shot) = await Setup();

        var placed = await Place(branch, Order(latte, shot, phone: "0901000001"));
        var tracking = $"/api/shop/branches/{branch}/orders/{placed.Str("trackingToken")}";
        var before = await api.Anonymous().Get(tracking);
        var order = InInbox(await cashier.Get("/api/online-orders"), placed.Str("code"));
        await cashier.Post($"/api/online-orders/{order.Id()}/confirm");
        var after = await api.Anonymous().Get(tracking);

        Assert.Equal("AwaitingConfirmation", before.Str("stage"));
        Assert.Equal((45000m + 10000m) * 2, before.Dec("total")); // server menu prices, topping per drink
        Assert.Equal("An", before.Str("customerName"));
        Assert.Equal("Preparing", after.Str("stage"));
        Assert.False(after["canCancel"]!.GetValue<bool>());
        var confirmed = InInbox(await cashier.Get("/api/online-orders"), placed.Str("code"));
        var open = (await cashier.Get("/api/cafe/orders/open")).Arr();
        var cafeOrder = open.First(o => o!.Str("code") == confirmed.Str("cafeOrderCode"))!;
        Assert.Equal(110000m, cafeOrder.Dec("total"));
    }

    [Fact]
    public async Task Transfer_order_shows_a_vietqr_and_is_paid_in_the_cashier_shift_when_confirmed()
    {
        var (cashier, branch, latte, _) = await Setup();
        var admin = await api.LoginAs("admin");
        await admin.Put("/api/app-settings/bank-account", new { bin = "970436", number = "0123 456 789", holderName = "cenvo coffee" });
        await Seeded.EnsureShiftOpen(cashier);
        Assert.True((await api.Anonymous().Get("/api/shop/checkout-options"))["acceptsTransfer"]!.GetValue<bool>());

        var placed = await Place(branch, Order(latte, payment: "Transfer", phone: "0901000002"));
        var tracked = await api.Anonymous().Get($"/api/shop/branches/{branch}/orders/{placed.Str("trackingToken")}");
        var transfer = tracked["transfer"]!;
        Assert.Equal("AwaitingTransfer", tracked.Str("stage"));
        Assert.Equal("Vietcombank", transfer.Str("bankName"));
        Assert.Equal("CENVO COFFEE", transfer.Str("holderName"));
        Assert.Equal(90000m, transfer.Dec("amount"));
        Assert.Contains("0123456789", transfer.Str("qrPayload"));
        Assert.Contains(transfer.Str("content"), transfer.Str("qrPayload"));

        var order = InInbox(await cashier.Get("/api/online-orders"), placed.Str("code"));
        await cashier.Post($"/api/online-orders/{order.Id()}/confirm");

        var code = InInbox(await cashier.Get("/api/online-orders"), placed.Str("code")).Str("cafeOrderCode");
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).ToString("yyyy-MM-dd");
        var paid = (await cashier.Get($"/api/cafe/orders?from={today}&to={today}&search={code}")).Arr().Single()!;
        Assert.Equal("Paid", paid.Str("status"));
        Assert.Equal(90000m, paid.Dec("total"));
    }

    [Fact]
    public async Task Transfer_order_turned_down_after_payment_is_owed_back_until_marked_refunded()
    {
        var (cashier, branch, latte, _) = await Setup();
        var admin = await api.LoginAs("admin");
        await admin.Put("/api/app-settings/bank-account", new { bin = "970436", number = "0123456789", holderName = "CENVO" });
        var placed = await Place(branch, Order(latte, payment: "Transfer", phone: "0901000003"));
        var id = InInbox(await cashier.Get("/api/online-orders"), placed.Str("code")).Id();

        await cashier.Post($"/api/online-orders/{id}/reject", new { reason = "Hết sữa tươi", moneyReceived = true });
        var owed = await api.Anonymous().Get($"/api/shop/branches/{branch}/orders/{placed.Str("trackingToken")}");
        var byCashier = await cashier.PostAsJsonAsync($"/api/online-orders/{id}/refunded", new { });
        var manager = await api.LoginAs("quanly1");
        await manager.Post($"/api/online-orders/{id}/refunded");
        var settled = InInbox(await cashier.Get("/api/online-orders"), placed.Str("code"));

        Assert.Equal(HttpStatusCode.Forbidden, byCashier.StatusCode); // the chain's bank account is not the cashier's

        Assert.Equal("Rejected", owed.Str("stage"));
        Assert.Equal("Hết sữa tươi", owed.Str("rejectReason"));
        Assert.True(owed["refundDue"]!.GetValue<bool>());
        Assert.False(owed["refunded"]!.GetValue<bool>());
        Assert.NotNull(settled["refundedAt"]);
        var again = await manager.PostAsJsonAsync($"/api/online-orders/{id}/refunded", new { });
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
    }

    [Fact]
    public async Task Customer_cannot_order_a_topping_alone_or_an_item_hidden_online()
    {
        var (_, branch, latte, shot) = await Setup();
        var manager = await api.LoginAs("quanly1");

        var toppingAlone = await api.Anonymous().PostAsJsonAsync($"/api/shop/branches/{branch}/cafe-orders", Order(shot, phone: "0901000004"));
        try
        {
            await manager.Put($"/api/catalog/products/{latte}/online", new { showOnline = false, description = (string?)null });
            var hidden = await api.Anonymous().PostAsJsonAsync($"/api/shop/branches/{branch}/cafe-orders", Order(latte, phone: "0901000004"));
            Assert.Equal(HttpStatusCode.BadRequest, hidden.StatusCode);
        }
        finally
        {
            await manager.Put($"/api/catalog/products/{latte}/online", new { showOnline = true, description = (string?)null });
        }
        Assert.Equal(HttpStatusCode.BadRequest, toppingAlone.StatusCode);
    }

    [Fact]
    public async Task Same_checkout_sent_twice_creates_one_order()
    {
        var (_, branch, latte, _) = await Setup();
        var requestId = Guid.NewGuid();

        var first = await Place(branch, Order(latte, phone: "0901000005", requestId: requestId));
        var second = await Place(branch, Order(latte, phone: "0901000005", requestId: requestId));

        Assert.Equal(first.Str("code"), second.Str("code"));
        Assert.Equal(first.Str("trackingToken"), second.Str("trackingToken"));
    }

    [Fact]
    public async Task Checkout_without_a_request_id_is_refused_so_it_cannot_reveal_another_order()
    {
        var (_, branch, latte, _) = await Setup();

        var missing = await api.Anonymous().PostAsJsonAsync($"/api/shop/branches/{branch}/cafe-orders",
            Order(latte, phone: "0901000009", requestId: Guid.Empty));

        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
    }

    [Fact]
    public async Task A_phone_may_have_three_orders_waiting_and_the_customer_can_cancel_one()
    {
        var (_, branch, latte, _) = await Setup();
        const string phone = "0901000006";
        var placed = new List<JsonNode>();
        for (var i = 0; i < 3; i++) placed.Add(await Place(branch, Order(latte, phone: phone)));

        var fourth = await api.Anonymous().PostAsJsonAsync($"/api/shop/branches/{branch}/cafe-orders", Order(latte, phone: phone));
        await api.Anonymous().Post($"/api/shop/branches/{branch}/orders/{placed[0].Str("trackingToken")}/cancel");
        var afterCancel = await api.Anonymous().PostAsJsonAsync($"/api/shop/branches/{branch}/cafe-orders", Order(latte, phone: phone));

        Assert.Equal(HttpStatusCode.BadRequest, fourth.StatusCode);
        Assert.Equal(HttpStatusCode.OK, afterCancel.StatusCode);
    }

    [Fact]
    public async Task Orders_stay_inside_their_branch()
    {
        var (_, branch, latte, _) = await Setup();
        var otherCashier = await api.LoginAs("thungan2");
        var otherBranch = (await api.Anonymous().Get("/api/shop/branches")).Arr()[1]!.Id();
        var placed = await Place(branch, Order(latte, phone: "0901000007"));
        var cashier = await api.LoginAs("thungan1");
        var id = InInbox(await cashier.Get("/api/online-orders"), placed.Str("code")).Id();

        Assert.DoesNotContain((await otherCashier.Get("/api/online-orders")).Arr(), o => o!.Str("code") == placed.Str("code"));
        Assert.Equal(HttpStatusCode.NotFound, (await otherCashier.PostAsJsonAsync($"/api/online-orders/{id}/confirm", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await api.Anonymous().GetAsync($"/api/shop/branches/{otherBranch}/orders/{placed.Str("trackingToken")}")).StatusCode);
    }
}
