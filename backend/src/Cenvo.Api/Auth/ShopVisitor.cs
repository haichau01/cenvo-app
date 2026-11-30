namespace Cenvo.Api.Auth;

/// <summary>
/// Anonymous shop customer looking at one branch. Branch-scoped queries (prices, stock) filter by that branch;
/// no roles, so nothing written under this identity can pass a staff permission check.
/// </summary>
public sealed record ShopVisitor(Guid BranchId) : ICurrentUser
{
    Guid? ICurrentUser.BranchId => BranchId;
    public Guid? UserId => null;
    public bool IsAllBranches => false;
    public bool IsInRole(string role) => false;
    public string FullName => "Khách online";
}
