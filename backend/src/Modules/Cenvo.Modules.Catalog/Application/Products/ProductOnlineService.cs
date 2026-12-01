namespace Cenvo.Modules.Catalog.Application.Products;

public record OnlineListingInput(bool ShowOnline, string? Description);

/// <summary>What customers see of a product on the shop: listed or not, and its description.</summary>
public class ProductOnlineService(AppDbContext db)
{
    public async Task SetListing(Guid id, OnlineListingInput input, CancellationToken ct)
    {
        var product = await db.Set<Product>().FindAsync([id], ct) ?? throw new NotFoundException("sản phẩm", id);
        product.SetOnlineListing(input.ShowOnline, input.Description);
        await db.SaveChangesAsync(ct);
    }
}
