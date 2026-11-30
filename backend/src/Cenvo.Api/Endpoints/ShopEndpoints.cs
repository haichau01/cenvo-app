using Cenvo.Modules.Storefront.Application.Branches;

namespace Cenvo.Api.Endpoints;

/// <summary>
/// Public shop API for customers (docs/STOREFRONT_PLAN.md). Everything here is anonymous: return only
/// customer-safe DTOs from the Storefront module, never internal ones (cost, stock levels, staff).
/// </summary>
public static class ShopEndpoints
{
    /// <summary>Swagger document name: <c>/swagger/shop/swagger.json</c>.</summary>
    public const string SwaggerDoc = "shop";
    private const string Prefix = "api/shop";

    public static bool Owns(string? relativePath) =>
        relativePath != null && (relativePath == Prefix || relativePath.StartsWith(Prefix + "/", StringComparison.OrdinalIgnoreCase));

    public static void MapShopEndpoints(this IEndpointRouteBuilder app)
    {
        var shop = app.MapGroup("/" + Prefix).WithTags("Cửa hàng (khách)")
            .AllowAnonymous().RequireRateLimiting(RateLimits.PublicShop);
        shop.MapGet("/branches", (ShopBranchQueryService svc, CancellationToken ct) => svc.List(ct));
    }
}
