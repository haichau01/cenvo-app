namespace Cenvo.Modules.Storefront.Application.Branches;

/// <summary>Branch as the public shop shows it. Only fields safe for anonymous visitors belong here.</summary>
public record ShopBranchDto(Guid Id, string Name, string? Address, string? Phone);

/// <summary>Read side of the public shop for branches (anonymous callers).</summary>
public class ShopBranchQueryService(IBranchDirectory branches)
{
    public async Task<List<ShopBranchDto>> List(CancellationToken ct) =>
        (await branches.Listing(ct)).Select(b => new ShopBranchDto(b.Id, b.Name, b.Address, b.Phone)).ToList();
}
