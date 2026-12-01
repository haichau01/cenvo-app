using Cenvo.Modules.Catalog.Application.Products;
using Cenvo.Modules.Storefront.Application.Branches;
using Cenvo.Modules.Storefront.Application.Cafe;
using Cenvo.Modules.Storefront.Application.CarWash;
using Cenvo.Modules.Storefront.Application.Orders;
using Cenvo.Modules.Storefront.Application.Products;

namespace Cenvo.Api.Endpoints;

/// <summary>
/// Public shop API for customers (docs/STOREFRONT_PLAN.md). Everything here is anonymous:
/// return only customer-safe DTOs from the Storefront module, never internal ones (cost, stock levels, staff).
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
        shop.MapGet("/car-wash", (ShopWashQueryService svc, CancellationToken ct) => svc.PriceList(ct));
        shop.MapGet("/checkout-options", (CheckoutOptionsQueryService svc, CancellationToken ct) => svc.Get(ct));
        MapProductImage(shop);

        // Prices and stock differ per branch: these run as a visitor of the branch in the URL.
        var branch = shop.MapGroup("/branches/{branchId:guid}").AddEndpointFilter(AsVisitorOfBranch);
        branch.MapGet("/cafe-menu", (Guid branchId, ShopCafeQueryService svc, CancellationToken ct) => svc.Menu(ct));
        branch.MapGet("/products", (Guid branchId, Guid? categoryId, string? q, ShopProductQueryService svc, CancellationToken ct) =>
            svc.List(categoryId, q, ct));
        branch.MapGet("/products/{id:guid}", (Guid branchId, Guid id, ShopProductQueryService svc, CancellationToken ct) => svc.Get(id, ct));
        branch.MapGet("/product-categories", (Guid branchId, ShopProductQueryService svc, CancellationToken ct) => svc.Categories(ct));
        MapOrders(branch);
    }

    /// <summary>Placing and following an order. The tracking token in the URL is the customer's only key to it.</summary>
    private static void MapOrders(RouteGroupBuilder branch)
    {
        branch.MapPost("/cafe-orders", (Guid branchId, PlaceCafeOrderInput i, ShopOrderService svc, CancellationToken ct) =>
            svc.PlaceCafeOrder(i, ct)).RequireRateLimiting(RateLimits.ShopOrders);
        // Table QR: the secret in the URL is the table's current one; it changes once the guests have paid.
        branch.MapGet("/tables/{qrToken}", (Guid branchId, string qrToken, ShopOrderQueryService svc, CancellationToken ct) =>
            svc.Table(qrToken, ct));
        branch.MapPost("/tables/{qrToken}/orders", (Guid branchId, string qrToken, PlaceTableOrderInput i, ShopOrderService svc,
            CancellationToken ct) => svc.PlaceTableOrder(qrToken, i, ct)).RequireRateLimiting(RateLimits.ShopOrders);
        branch.MapGet("/orders/{token}", (Guid branchId, string token, ShopOrderQueryService svc, CancellationToken ct) =>
            svc.Track(token, ct));
        branch.MapPost("/orders/{token}/cancel", (Guid branchId, string token, ShopOrderService svc, CancellationToken ct) =>
            svc.Cancel(token, ct)).RequireRateLimiting(RateLimits.ShopOrders);
    }

    /// <summary>Unknown or closed branch → 404; otherwise branch-scoped queries see that branch only.</summary>
    private static async ValueTask<object?> AsVisitorOfBranch(EndpointFilterInvocationContext ctx, EndpointFilterDelegate next)
    {
        var http = ctx.HttpContext;
        var branchId = Guid.Parse((string)http.Request.RouteValues["branchId"]!);
        if (!await http.RequestServices.GetRequiredService<ShopBranchQueryService>().IsOpen(branchId, http.RequestAborted))
            throw new NotFoundException("chi nhánh", branchId);
        http.RequestServices.GetRequiredService<CurrentUser>().RunAs(new ShopVisitor(branchId));
        return await next(ctx);
    }

    /// <summary>Product images are public (menu, shop, POS); the URL carries ?v=&lt;key&gt;, so the bytes can be cached for good.</summary>
    private static void MapProductImage(RouteGroupBuilder shop) =>
        shop.MapGet("/products/{id:guid}/image", async (Guid id, HttpContext http, ProductImageService svc, CancellationToken ct) =>
        {
            var image = await svc.Open(id, ct);
            http.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
            http.Response.Headers.XContentTypeOptions = "nosniff";
            return Results.File(image.Content, image.ContentType);
        }).RequireRateLimiting(RateLimits.ShopImages); // overrides the group's API limit: a page loads many pictures
}
