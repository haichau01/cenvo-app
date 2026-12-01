using Cenvo.Modules.Storefront.Domain;

namespace Cenvo.Tests.Unit;

public class StockAvailabilityTests
{
    [Theory]
    [InlineData(false, 0, 5, ShopStock.InStock)]     // not tracked (made to order): always available
    [InlineData(true, 0, 5, ShopStock.OutOfStock)]
    [InlineData(true, -2, 5, ShopStock.OutOfStock)]  // negative stock allowed at the branch
    [InlineData(true, 5, 5, ShopStock.Low)]          // at the reorder level
    [InlineData(true, 0.5, 0, ShopStock.InStock)]    // no reorder level set
    [InlineData(true, 6, 5, ShopStock.InStock)]
    public void Customers_see_a_status_not_the_quantity(bool trackStock, decimal onHand, decimal minStock, ShopStock expected) =>
        Assert.Equal(expected, StockAvailability.Of(trackStock, onHand, minStock));
}
