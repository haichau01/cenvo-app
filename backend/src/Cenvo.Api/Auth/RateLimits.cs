using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Cenvo.Api.Auth;

/// <summary>Rate limits for endpoints that check a password (login, manager approval) — slows down guessing.</summary>
public static class RateLimits
{
    public const string Credentials = nameof(Credentials);
    public const string PublicShop = nameof(PublicShop);
    public const string ShopImages = nameof(ShopImages);
    public const string ShopOrders = nameof(ShopOrders);
    /// <summary>Placing or cancelling orders from one address: a family ordering is far below this, a script is not.</summary>
    private const int ShopOrdersPerMinute = 10;
    private const int DefaultAttemptsPerMinute = 10;
    private const int PublicShopRequestsPerMinute = 120;
    /// <summary>A catalog page shows up to 200 pictures at once; the browser then caches them for good.</summary>
    private const int ShopImagesPerMinute = 600;
    private const string TooMany = "Thử quá nhiều lần. Đợi một phút rồi thử lại.";

    /// <param name="attemptsPerMinute">From config <c>RateLimits:CredentialAttemptsPerMinute</c> (tests raise it).</param>
    /// <param name="shopOrdersPerMinute">From config <c>RateLimits:ShopOrdersPerMinute</c> (tests raise it).</param>
    public static IServiceCollection AddCenvoRateLimits(this IServiceCollection services, int? attemptsPerMinute, int? shopOrdersPerMinute = null)
    {
        var limit = attemptsPerMinute ?? DefaultAttemptsPerMinute;
        var shopOrdersLimit = shopOrdersPerMinute ?? ShopOrdersPerMinute;
        return services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            // Per signed-in user (a cashier guessing a manager's password), otherwise per IP address (login).
            o.AddPolicy(Credentials, http => RateLimitPartition.GetFixedWindowLimiter(
                http.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = limit, Window = TimeSpan.FromMinutes(1) }));
            // Public shop: anonymous visitors, per IP address. Generous for browsing, stops scraping loops.
            o.AddPolicy(PublicShop, http => RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = PublicShopRequestsPerMinute, Window = TimeSpan.FromMinutes(1) }));
            o.AddPolicy(ShopImages, http => RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = ShopImagesPerMinute, Window = TimeSpan.FromMinutes(1) }));
            o.AddPolicy(ShopOrders, http => RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = shopOrdersLimit, Window = TimeSpan.FromMinutes(1) }));
            o.OnRejected = (context, ct) =>
                new ValueTask(context.HttpContext.Response.WriteAsJsonAsync(new { title = TooMany }, ct));
        });
    }
}
