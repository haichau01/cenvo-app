namespace Cenvo.Modules.Catalog.Domain;

public class Product : BaseEntity, ISoftDelete
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public ProductKind Kind { get; set; }
    public Guid? CategoryId { get; set; }
    public Category? Category { get; set; }
    /// <summary>Base unit: stock is always counted in this unit.</summary>
    public Guid BaseUnitId { get; set; }
    public Unit? BaseUnit { get; set; }
    /// <summary>Default selling price (a branch can override it with ProductPrice).</summary>
    public decimal DefaultPrice { get; set; }
    /// <summary>Minimum stock level (base unit) — alerts when below.</summary>
    [Precision(18, 3)] public decimal MinStock { get; set; }
    /// <summary>Whether stock is tracked. Prepared drinks are not — inventory deducts by recipe.</summary>
    public bool TrackStock { get; set; } = true;
    /// <summary>Each unit carries a serial number, entered when it is received and picked when it is sold or moved.</summary>
    public bool HasSerial { get; set; }
    /// <summary>Warranty given to the buyer, in months (0 = none).</summary>
    public int WarrantyMonths { get; set; }
    public bool IsActive { get; set; } = true;
    public string? ImageUrl { get; set; }
    /// <summary>Storage key of the uploaded image (null = none uploaded; <see cref="ImageUrl"/> may still be an external link).</summary>
    public string? ImageKey { get; private set; }
    /// <summary>Listed on the customer shop. On by default: managers switch off what they don't sell online.</summary>
    public bool ShowOnline { get; private set; } = true;
    /// <summary>Shown to customers on the shop (specs, taste, size…).</summary>
    public string? Description { get; private set; }
    public bool IsDeleted { get; set; }
    public List<ProductUnit> Units { get; set; } = [];

    public const int MaxWarrantyMonths = 120;
    public const int MaxDescriptionLength = 1000;
    /// <summary>Product images are shown on customers' phones: the staff app shrinks them before upload.</summary>
    public const long MaxImageBytes = 1024 * 1024;

    public void SetOnlineListing(bool showOnline, string? description)
    {
        var text = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (text?.Length > MaxDescriptionLength) throw new BusinessException(CatalogErrors.DescriptionTooLong);
        ShowOnline = showOnline;
        Description = text;
    }

    /// <returns>The key of the image it replaces (to delete after saving), or null.</returns>
    public string? SetImage(string key, string url)
    {
        var previous = ImageKey;
        ImageKey = key;
        ImageUrl = url;
        return previous;
    }

    /// <returns>The key of the removed image (to delete after saving), or null.</returns>
    public string? RemoveImage()
    {
        var previous = ImageKey;
        ImageKey = null;
        ImageUrl = null;
        return previous;
    }

    /// <param name="hasStock">The product already has stock movements: serial tracking can no longer be switched.</param>
    public void SetSerialTracking(bool hasSerial, int warrantyMonths, bool hasStock)
    {
        // Café and car wash issue stock without serials, so only merchandise may carry them.
        if (hasSerial && (!TrackStock || Kind != ProductKind.Merchandise)) throw new BusinessException(CatalogErrors.SerialNeedsStock);
        if (warrantyMonths is < 0 or > MaxWarrantyMonths) throw new BusinessException(CatalogErrors.InvalidWarranty);
        if (hasSerial != HasSerial && hasStock) throw new BusinessException(CatalogErrors.SerialLocked);
        HasSerial = hasSerial;
        WarrantyMonths = warrantyMonths;
    }

    /// <summary>Replaces the conversion units (skips the base unit and factors ≤ 0).</summary>
    public void SetUnits(IEnumerable<(Guid UnitId, decimal Factor)> units)
    {
        var wanted = units.Where(u => u.UnitId != BaseUnitId && u.Factor > 0).ToList();
        Units.RemoveAll(u => wanted.All(w => w.UnitId != u.UnitId));
        foreach (var (unitId, factor) in wanted)
        {
            var existing = Units.FirstOrDefault(u => u.UnitId == unitId);
            if (existing != null) existing.Factor = factor;
            else Units.Add(new ProductUnit { ProductId = Id, UnitId = unitId, Factor = factor });
        }
    }
}
