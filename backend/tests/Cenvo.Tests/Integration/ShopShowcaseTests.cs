using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace Cenvo.Tests.Integration;

[Collection(ApiCollection.Name)]
public class ShopShowcaseTests(ApiFixture api)
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0, 1, 2, 3];

    private async Task<(Guid First, Guid Second)> Branches()
    {
        var branches = (await api.Anonymous().Get("/api/shop/branches")).Arr();
        return (branches[0]!.Id(), branches[1]!.Id());
    }

    private static JsonNode? Find(JsonNode list, Guid id) => list.Arr().FirstOrDefault(i => i!.Id() == id);

    [Fact]
    public async Task Cafe_menu_shows_the_price_of_the_branch_the_visitor_picked()
    {
        var manager = await api.LoginAs("quanly1"); // works at the first branch
        var latte = await Seeded.ProductId(manager, "CF-LATTE");
        var (first, second) = await Branches();
        try
        {
            await manager.Put($"/api/catalog/products/{latte}/branch-price", new { price = 47000 });

            var atFirst = Find(await api.Anonymous().Get($"/api/shop/branches/{first}/cafe-menu"), latte)!;
            var atSecond = Find(await api.Anonymous().Get($"/api/shop/branches/{second}/cafe-menu"), latte)!;

            Assert.Equal(47000m, atFirst.Dec("price"));
            Assert.Equal(45000m, atSecond.Dec("price"));
            Assert.Equal("Cà phê", atFirst.Str("categoryName"));
        }
        finally
        {
            await manager.Put($"/api/catalog/products/{latte}/branch-price", new { price = (decimal?)null });
        }
    }

    [Fact]
    public async Task Item_switched_off_online_disappears_from_the_shop_but_stays_on_the_pos()
    {
        var manager = await api.LoginAs("quanly1");
        var latte = await Seeded.ProductId(manager, "CF-LATTE");
        var (first, _) = await Branches();
        try
        {
            await manager.Put($"/api/catalog/products/{latte}/online", new { showOnline = false, description = (string?)null });

            Assert.Null(Find(await api.Anonymous().Get($"/api/shop/branches/{first}/cafe-menu"), latte));
            var pos = (await manager.Get("/api/cafe/menu")).Arr();
            Assert.Contains(pos, i => i!.Id("productId") == latte);
        }
        finally
        {
            await manager.Put($"/api/catalog/products/{latte}/online", new { showOnline = true, description = (string?)null });
        }
    }

    [Fact]
    public async Task Appliance_shows_retail_price_and_stock_status_but_no_quantity_or_cost()
    {
        var manager = await api.LoginAs("quanly1");
        var cooker = await Seeded.ProductId(manager, "GD-NOICOM");
        var (first, _) = await Branches();
        await manager.Put($"/api/catalog/products/{cooker}/online", new { showOnline = true, description = "  Lòng nồi chống dính.  " });

        var listed = Find(await api.Anonymous().Get($"/api/shop/branches/{first}/products?q=Nồi"), cooker)!;
        var detail = await api.Anonymous().Get($"/api/shop/branches/{first}/products/{cooker}");

        Assert.Equal(1290000m, listed.Dec("price"));
        Assert.Contains(listed.Str("stock"), new[] { "InStock", "Low", "OutOfStock" });
        Assert.Equal("Lòng nồi chống dính.", detail.Str("description"));
        var fields = detail.AsObject().Select(p => p.Key).ToList();
        Assert.DoesNotContain(fields, f => f.Contains("cost", StringComparison.OrdinalIgnoreCase) || f.Contains("quantity", StringComparison.OrdinalIgnoreCase));
        Assert.Contains((await api.Anonymous().Get($"/api/shop/branches/{first}/product-categories")).Arr(), c => c!.Str("name") == "Gia dụng");
    }

    [Fact]
    public async Task Unknown_branch_is_not_found()
    {
        var response = await api.Anonymous().GetAsync($"/api/shop/branches/{Guid.NewGuid()}/cafe-menu");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Car_wash_price_list_has_a_price_per_vehicle_type()
    {
        var list = await api.Anonymous().Get("/api/shop/car-wash");

        var service = list["services"]!.Arr().First()!;
        Assert.NotEmpty(service["prices"]!.Arr());
        Assert.True(service["durationMinutes"]!.GetValue<int>() > 0);
    }

    [Fact]
    public async Task Manager_uploads_a_product_image_that_visitors_can_load()
    {
        var manager = await api.LoginAs("quanly1");
        var cashier = await api.LoginAs("thungan1");
        var bottle = await Seeded.ProductId(manager, "GD-BINH");
        try
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await UploadImage(cashier, bottle, Png)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await UploadImage(manager, bottle, "not an image"u8.ToArray())).StatusCode);

            var uploaded = await UploadImage(manager, bottle, Png);
            uploaded.EnsureSuccessStatusCode();
            var url = (await uploaded.Content.ReadFromJsonAsync<JsonNode>())!.Str("imageUrl");
            var image = await api.Anonymous().GetAsync(url);

            Assert.Equal(HttpStatusCode.OK, image.StatusCode);
            Assert.Equal("image/png", image.Content.Headers.ContentType!.MediaType);
            Assert.Equal(Png, await image.Content.ReadAsByteArrayAsync());
        }
        finally
        {
            (await manager.DeleteAsync($"/api/catalog/products/{bottle}/image")).EnsureSuccessStatusCode();
        }
        Assert.Equal(HttpStatusCode.NotFound, (await api.Anonymous().GetAsync($"/api/shop/products/{bottle}/image")).StatusCode);
    }

    [Fact]
    public async Task A_page_full_of_pictures_is_not_throttled_by_the_api_limit()
    {
        var visitor = api.Anonymous();
        var missing = Guid.NewGuid();

        for (var i = 0; i < 130; i++) // more than the 120 API calls a minute allowed per address
        {
            var response = await visitor.GetAsync($"/api/shop/products/{missing}/image");
            Assert.NotEqual(HttpStatusCode.TooManyRequests, response.StatusCode);
        }
    }

    [Fact]
    public async Task Description_longer_than_the_limit_is_refused()
    {
        var manager = await api.LoginAs("quanly1");
        var bottle = await Seeded.ProductId(manager, "GD-BINH");

        var response = await manager.PutAsJsonAsync($"/api/catalog/products/{bottle}/online",
            new { showOnline = true, description = new string('a', 1001) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static Task<HttpResponseMessage> UploadImage(HttpClient c, Guid productId, byte[] bytes)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png"); // the server must ignore what the client claims
        return c.PutAsync($"/api/catalog/products/{productId}/image", new MultipartFormDataContent { { file, "file", "anh.png" } });
    }
}
