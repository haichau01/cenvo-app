using System.Net;

namespace Cenvo.Tests.Integration;

[Collection(ApiCollection.Name)]
public class ShopAccessTests(ApiFixture api)
{
    [Fact]
    public async Task Visitor_lists_branches_with_contact_details_only()
    {
        var branches = (await api.Anonymous().Get("/api/shop/branches")).Arr();

        Assert.NotEmpty(branches);
        foreach (var branch in branches)
        {
            var fields = branch!.AsObject().Select(p => p.Key).Order();
            Assert.Equal(["address", "id", "name", "phone"], fields);
        }
    }

    [Fact]
    public async Task Shop_api_document_describes_only_public_shop_endpoints()
    {
        var paths = (await api.Anonymous().Get("/swagger/shop/swagger.json"))["paths"]!.AsObject().Select(p => p.Key).ToList();

        Assert.Contains("/api/shop/branches", paths);
        Assert.All(paths, p => Assert.StartsWith("/api/shop/", p));
    }

    [Theory]
    [InlineData("/api/branches")]
    [InlineData("/api/cafe/orders/open")]
    [InlineData("/api/catalog/products")]
    public async Task Visitor_cannot_reach_internal_endpoints(string url)
    {
        var response = await api.Anonymous().GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
