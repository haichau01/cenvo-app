using System.Security.Claims;

namespace Cenvo.Api.Auth;

public static class CenvoClaims
{
    public const string Branch = "branch_id";
    public const string FullName = "full_name";
}

/// <summary>Current user from the JWT; seeding / background jobs run as a <see cref="SystemUser"/> via <see cref="RunAs"/>.</summary>
public class CurrentUser(IHttpContextAccessor http) : ICurrentUser
{
    private ICurrentUser? _runAs;

    public void RunAs(ICurrentUser user) => _runAs = user;

    private ClaimsPrincipal? Principal => http.HttpContext?.User;

    public Guid? UserId => _runAs != null ? _runAs.UserId : ParseGuid(Principal?.FindFirstValue(ClaimTypes.NameIdentifier));

    public Guid? BranchId => _runAs != null ? _runAs.BranchId : ParseGuid(Principal?.FindFirstValue(CenvoClaims.Branch));

    /// <summary>An admin without a selected branch sees the whole chain; once a branch is selected, only that branch.</summary>
    public bool IsAllBranches => _runAs?.IsAllBranches ?? (IsInRole(Roles.Admin) && BranchId == null);

    public bool IsInRole(string role) => _runAs?.IsInRole(role) ?? Principal?.IsInRole(role) ?? false;

    public string FullName => _runAs != null ? _runAs.FullName : Principal?.FindFirstValue(CenvoClaims.FullName) ?? "";

    private static Guid? ParseGuid(string? value) => Guid.TryParse(value, out var id) ? id : null;
}

/// <summary>
/// The signed-in owner acting on the whole chain (payroll adds up every branch): same person, Admin role, all branches,
/// whatever branch the session has selected. Only set behind the Admin policy (<see cref="ChainWide"/>).
/// </summary>
public sealed record WholeChainUser(Guid? UserId, string FullName) : ICurrentUser
{
    public Guid? BranchId => null;
    public bool IsAllBranches => true;
    public bool IsInRole(string role) => role == Roles.Admin;
}

public static class ChainWide
{
    /// <summary>Runs the group's endpoints as <see cref="WholeChainUser"/>. Put it only on groups that require <see cref="Policies.Admin"/>.</summary>
    public static RouteGroupBuilder RunChainWide(this RouteGroupBuilder group) =>
        group.AddEndpointFilter(async (ctx, next) =>
        {
            var current = ctx.HttpContext.RequestServices.GetRequiredService<CurrentUser>();
            if (!current.IsInRole(Roles.Admin)) return Results.Forbid(); // belt and braces: the policy already checked
            current.RunAs(new WholeChainUser(current.UserId, current.FullName));
            return await next(ctx);
        });
}
