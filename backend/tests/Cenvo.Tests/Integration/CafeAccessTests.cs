using System.Net;
using System.Net.Http.Json;

namespace Cenvo.Tests.Integration;

[Collection(ApiCollection.Name)]
public class CafeAccessTests(ApiFixture api)
{
    [Theory]
    [InlineData("ruaxe1")]
    [InlineData("thukho1")]
    public async Task Staff_outside_the_cafe_cannot_take_orders_or_read_the_kitchen(string userName)
    {
        var outsider = await api.LoginAs(userName);

        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.GetAsync("/api/cafe/orders/open")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.PostAsJsonAsync("/api/cafe/orders", new { type = "TakeAway" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.GetAsync("/api/cafe/kitchen")).StatusCode);
    }

    [Fact]
    public async Task Barista_can_run_the_kitchen_and_take_orders()
    {
        var barista = await api.LoginAs("phache1");

        Assert.Equal(HttpStatusCode.OK, (await barista.GetAsync("/api/cafe/kitchen")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await barista.GetAsync("/api/cafe/orders/open")).StatusCode);
    }
}
