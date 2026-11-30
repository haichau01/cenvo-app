using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Cenvo.Tests.Integration;

[Collection(ApiCollection.Name)]
public class AppSettingsFlowTests(ApiFixture api)
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0, 1, 2, 3];

    private static Task<HttpResponseMessage> UploadLogo(HttpClient c, byte[] bytes)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png"); // the server must ignore what the client claims
        return c.PutAsync("/api/app-settings/logo", new MultipartFormDataContent { { file, "file", "logo.png" } });
    }

    [Fact]
    public async Task Owner_renames_the_app_and_anyone_can_read_it_before_login()
    {
        var admin = await api.LoginAs("admin");
        var manager = await api.LoginAs("quanly1");
        var anonymous = api.Anonymous();

        await admin.Put("/api/app-settings", new { appName = "  Cà phê Gió  " });
        Assert.Equal("Cà phê Gió", (await anonymous.Get("/api/app-settings")).Str("appName"));

        var refused = await manager.PutAsJsonAsync("/api/app-settings", new { appName = "Khác" });
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        var blank = await admin.PutAsJsonAsync("/api/app-settings", new { appName = "   " });
        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);

        await admin.Put("/api/app-settings", new { appName = "Cenvo" });
    }

    [Fact]
    public async Task Owner_uploads_a_logo_that_is_served_publicly_and_can_be_removed()
    {
        var admin = await api.LoginAs("admin");
        var manager = await api.LoginAs("quanly1");
        var anonymous = api.Anonymous();

        (await UploadLogo(admin, Png)).EnsureSuccessStatusCode();
        var logoUrl = (await anonymous.Get("/api/app-settings")).Str("logoUrl");
        var logo = await anonymous.GetAsync(logoUrl);
        Assert.Equal(HttpStatusCode.OK, logo.StatusCode);
        Assert.Equal("image/png", logo.Content.Headers.ContentType?.MediaType);
        Assert.Equal(Png, await logo.Content.ReadAsByteArrayAsync());

        Assert.Equal(HttpStatusCode.Forbidden, (await UploadLogo(manager, Png)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await UploadLogo(admin, "<svg onload=alert(1)>"u8.ToArray())).StatusCode);

        (await admin.DeleteAsync("/api/app-settings/logo")).EnsureSuccessStatusCode();
        Assert.Null((await anonymous.Get("/api/app-settings"))["logoUrl"]);
        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync("/api/app-settings/logo")).StatusCode);
    }
}
