using Cenvo.Modules.CarWash.Domain;

namespace Cenvo.Modules.Storefront.Application.CarWash;

public record ShopWashPriceDto(VehicleType VehicleType, decimal Price);

public record ShopWashServiceDto
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required int DurationMinutes { get; init; }
    public required ShopWashPriceDto[] Prices { get; init; }
}

public record ShopWashPackageDto
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required string ServiceName { get; init; }
    /// <summary>Null = any vehicle type.</summary>
    public VehicleType? VehicleType { get; init; }
    public required decimal Price { get; init; }
    public required int Uses { get; init; }
    public required int ValidDays { get; init; }
}

public record ShopWashPriceListDto(List<ShopWashServiceDto> Services, List<ShopWashPackageDto> Packages);

/// <summary>Car wash price list for customers. Services and packages are chain-wide, so no branch is needed.</summary>
public class ShopWashQueryService(AppDbContext db)
{
    public async Task<ShopWashPriceListDto> PriceList(CancellationToken ct)
    {
        var services = await db.Set<WashOffering>().AsNoTracking()
            .Where(o => o.IsActive)
            .OrderBy(o => o.SortOrder).ThenBy(o => o.Name)
            .Take(Limits.MaxListSize)
            .Select(o => new ShopWashServiceDto
            {
                Id = o.Id,
                Name = o.Name,
                DurationMinutes = o.DurationMinutes,
                Prices = o.Prices.OrderBy(p => p.VehicleType).Select(p => new ShopWashPriceDto(p.VehicleType, p.Price)).ToArray(),
            })
            .ToListAsync(ct);

        var offerings = db.Set<WashOffering>();
        var packages = await db.Set<MembershipPackage>().AsNoTracking()
            .Where(p => p.IsActive && offerings.Any(o => o.Id == p.OfferingId && o.IsActive)) // only packages that can still be used
            .OrderBy(p => p.Price)
            .Take(Limits.MaxListSize)
            .Select(p => new ShopWashPackageDto
            {
                Id = p.Id,
                Name = p.Name,
                ServiceName = offerings.Where(o => o.Id == p.OfferingId).Select(o => o.Name).FirstOrDefault() ?? "",
                VehicleType = p.VehicleType,
                Price = p.Price,
                Uses = p.Uses,
                ValidDays = p.ValidDays,
            })
            .ToListAsync(ct);

        return new ShopWashPriceListDto(services, packages);
    }
}
