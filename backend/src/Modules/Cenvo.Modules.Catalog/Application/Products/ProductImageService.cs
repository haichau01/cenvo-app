namespace Cenvo.Modules.Catalog.Application.Products;

public record ProductImageFile(Stream Content, string ContentType);
public record ProductImageDto(string ImageUrl);

/// <summary>
/// Uploaded product images. Files are recognised by their bytes and stored under server-generated keys;
/// they are public (menu, shop), so the URL carries the key's name to bust caches when the image changes.
/// </summary>
public class ProductImageService(AppDbContext db, IPhotoStorage storage)
{
    /// <summary>Public, anonymous route that serves the image (mapped by the Api's shop endpoints).</summary>
    public static string PublicUrl(Guid productId, string key) =>
        $"/api/shop/products/{productId}/image?v={Path.GetFileNameWithoutExtension(key)}";

    public async Task<ProductImageDto> Upload(Guid productId, Stream content, long length, CancellationToken ct)
    {
        if (length <= 0) throw new BusinessException(CatalogErrors.NoImage);
        if (length > Product.MaxImageBytes) throw new BusinessException(CatalogErrors.ImageTooLarge);

        var product = await Load(productId, ct);
        var (format, buffered) = await Inspect(content, length, ct);
        var key = await storage.Save(buffered, format.Extension, ct);
        string? replaced;
        try
        {
            replaced = product.SetImage(key, PublicUrl(productId, key));
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            storage.Delete(key); // no record → no orphan file
            throw;
        }
        if (replaced != null) storage.Delete(replaced);
        return new ProductImageDto(product.ImageUrl!);
    }

    public async Task Remove(Guid productId, CancellationToken ct)
    {
        var product = await Load(productId, ct);
        var removed = product.RemoveImage();
        await db.SaveChangesAsync(ct);
        if (removed != null) storage.Delete(removed);
    }

    public async Task<ProductImageFile> Open(Guid productId, CancellationToken ct)
    {
        var key = await db.Set<Product>().AsNoTracking()
            .Where(p => p.Id == productId && p.ImageKey != null)
            .Select(p => p.ImageKey!)
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException("ảnh sản phẩm", productId);
        var stream = storage.Open(key) ?? throw new NotFoundException("tệp ảnh", productId);
        return new ProductImageFile(stream, ContentTypeOf(key));
    }

    private async Task<Product> Load(Guid id, CancellationToken ct) =>
        await db.Set<Product>().FindAsync([id], ct) ?? throw new NotFoundException("sản phẩm", id);

    /// <summary>Copies the upload into memory (≤ 1 MB) and recognises the image from its first bytes.</summary>
    private static async Task<(ImageFormat.Format Format, MemoryStream Buffered)> Inspect(Stream content, long length, CancellationToken ct)
    {
        var buffered = new MemoryStream((int)length);
        await content.CopyToAsync(buffered, ct);
        if (buffered.Length > Product.MaxImageBytes) throw new BusinessException(CatalogErrors.ImageTooLarge);
        var header = buffered.GetBuffer().AsSpan(0, (int)Math.Min(buffered.Length, ImageFormat.HeaderLength));
        var format = ImageFormat.Detect(header) ?? throw new BusinessException(CatalogErrors.NotAnImage);
        buffered.Position = 0;
        return (format, buffered);
    }

    private static string ContentTypeOf(string key) => ImageFormat.FromExtension(Path.GetExtension(key)).ContentType;
}
