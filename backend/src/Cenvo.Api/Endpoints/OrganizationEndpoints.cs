using Cenvo.Modules.Organization.Application.Branches;
using Cenvo.Modules.Organization.Application.Settings;
using Cenvo.Modules.Organization.Application.Users;
using Cenvo.Modules.Organization.Contracts;
using Cenvo.Modules.Organization.Domain;
using Microsoft.AspNetCore.Mvc;

namespace Cenvo.Api.Endpoints;

public static class OrganizationEndpoints
{
    public static void MapOrganizationEndpoints(this IEndpointRouteBuilder app)
    {
        var branches = app.MapGroup("/api/branches").WithTags("Chi nhánh").RequireAuthorization();
        branches.MapGet("/", (BranchService svc, CancellationToken ct) => svc.List(ct));
        branches.MapPost("/", (BranchInput i, BranchService svc, CancellationToken ct) => svc.Save(null, i, ct)).RequireAuthorization(Policies.Admin);
        branches.MapPut("/{id:guid}", (Guid id, BranchInput i, BranchService svc, CancellationToken ct) => svc.Save(id, i, ct)).RequireAuthorization(Policies.Admin);

        // GET is anonymous: the name is shown on the login screen, before anyone signs in.
        var settings = app.MapGroup("/api/app-settings").WithTags("Thiết lập");
        settings.MapGet("/", (AppSettingsService svc, CancellationToken ct) => svc.Get(ct)).AllowAnonymous();
        settings.MapPut("/", (AppSettingsInput i, AppSettingsService svc, CancellationToken ct) => svc.Save(i, ct))
            .RequireAuthorization(Policies.Admin);
        MapLogo(settings);
        // Receiving account for online VietQR payments: one for the whole chain, owner only.
        settings.MapGet("/bank-account", (BankAccountService svc, CancellationToken ct) => svc.Get(ct)).RequireAuthorization(Policies.Admin);
        settings.MapPut("/bank-account", (BankAccountInput i, BankAccountService svc, CancellationToken ct) => svc.Save(i, ct))
            .RequireAuthorization(Policies.Admin);
        settings.MapDelete("/bank-account", (BankAccountService svc, CancellationToken ct) => svc.Remove(ct)).RequireAuthorization(Policies.Admin);

        var users = app.MapGroup("/api/users").WithTags("Người dùng").RequireAuthorization(Policies.Admin);
        users.MapGet("/", (UserService svc, CancellationToken ct) => svc.List(ct));
        users.MapPost("/", (UserAccountInput i, UserService svc, CancellationToken ct) => svc.Save(null, i, ct));
        users.MapPut("/{id:guid}", (Guid id, UserAccountInput i, UserService svc, CancellationToken ct) => svc.Save(id, i, ct));
    }

    /// <summary>Upload limit for the logo request (logo ≤ 512 KB, plus multipart overhead).</summary>
    private const long LogoRequestLimit = AppSettings.MaxLogoBytes + 64 * 1024;

    private static void MapLogo(RouteGroupBuilder settings)
    {
        // Public like the name; the URL carries ?v=<version>, so the bytes can be cached for good.
        settings.MapGet("/logo", async (HttpContext http, AppSettingsService svc, CancellationToken ct) =>
        {
            var logo = await svc.OpenLogo(ct);
            http.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
            http.Response.Headers.XContentTypeOptions = "nosniff";
            return Results.File(logo.Content, logo.ContentType);
        }).AllowAnonymous();
        // JWT in the Authorization header (no cookies) → no CSRF risk, so the form needs no antiforgery token.
        settings.MapPut("/logo", (IFormFile file, AppSettingsService svc, CancellationToken ct) =>
                svc.UploadLogo(file.OpenReadStream(), file.Length, ct))
            .RequireAuthorization(Policies.Admin)
            .DisableAntiforgery()
            .WithMetadata(new RequestSizeLimitAttribute(LogoRequestLimit));
        settings.MapDelete("/logo", (AppSettingsService svc, CancellationToken ct) => svc.RemoveLogo(ct))
            .RequireAuthorization(Policies.Admin);
    }
}
