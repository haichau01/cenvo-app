namespace Cenvo.Modules.Storefront.Domain;

/// <summary>What customers are told about stock: never the quantity itself.</summary>
public enum ShopStock { InStock = 1, Low = 2, OutOfStock = 3 }

public static class StockAvailability
{
    /// <param name="onHand">Quantity in the branch's warehouses, base unit.</param>
    /// <param name="minStock">The product's reorder level; at or below it the item is shown as running low.</param>
    public static ShopStock Of(bool trackStock, decimal onHand, decimal minStock)
    {
        if (!trackStock) return ShopStock.InStock;
        if (onHand <= 0) return ShopStock.OutOfStock;
        return onHand <= minStock ? ShopStock.Low : ShopStock.InStock;
    }
}
