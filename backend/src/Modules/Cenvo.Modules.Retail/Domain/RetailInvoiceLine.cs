namespace Cenvo.Modules.Retail.Domain;

/// <summary>One product on an invoice. Name, price and warranty are captured at sale time. Quantity is in the base unit.</summary>
public class RetailInvoiceLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid InvoiceId { get; set; }
    public Guid ProductId { get; set; }
    public string ProductCode { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string UnitName { get; set; } = "";
    [Precision(18, 3)] public decimal Quantity { get; set; }
    /// <summary>Price from the customer's price list.</summary>
    public decimal ListPrice { get; set; }
    /// <summary>Price actually charged (differs from the list price only with a manager's approval).</summary>
    public decimal UnitPrice { get; set; }
    public decimal Amount { get; set; }
    public int WarrantyMonths { get; set; }
    public List<string> Serials { get; set; } = [];
    [Precision(18, 3)] public decimal ReturnedQuantity { get; set; }
    public List<string> ReturnedSerials { get; set; } = [];

    public decimal RemainingQuantity => Quantity - ReturnedQuantity;
    public bool PriceChanged => UnitPrice != ListPrice;

    /// <param name="serials">Already normalized.</param>
    public static RetailInvoiceLine Create(SaleProduct product, decimal quantity, decimal? unitPrice, IReadOnlyList<string> serials)
    {
        if (quantity <= 0) throw new BusinessException(RetailErrors.QuantityMustBePositive);
        if (!product.HasSerial && serials.Count > 0) throw new BusinessException(RetailErrors.SerialNotAllowed(product.Name));
        if (product.HasSerial && serials.Count != quantity)
            throw new BusinessException(RetailErrors.SerialCountMismatch(product.Name, quantity, serials.Count));
        var price = unitPrice ?? product.ListPrice;
        if (price < 0) throw new BusinessException(RetailErrors.InvalidPrice);
        return new RetailInvoiceLine
        {
            ProductId = product.Id, ProductCode = product.Code, ProductName = product.Name, UnitName = product.UnitName,
            Quantity = quantity, ListPrice = product.ListPrice, UnitPrice = Money.Vnd(price), Amount = Money.Vnd(price * quantity),
            WarrantyMonths = product.WarrantyMonths, Serials = serials.ToList(),
        };
    }

    public void Return(decimal quantity, IReadOnlyList<string> serials)
    {
        if (quantity <= 0) throw new BusinessException(RetailErrors.QuantityMustBePositive);
        if (quantity > RemainingQuantity) throw new BusinessException(RetailErrors.ReturnTooMany);
        if (Serials.Count > 0)
        {
            if (serials.Count != quantity) throw new BusinessException(RetailErrors.SerialCountMismatch(ProductName, quantity, serials.Count));
            if (serials.Any(s => !Serials.Contains(s) || ReturnedSerials.Contains(s)) || serials.Distinct().Count() != serials.Count)
                throw new BusinessException(RetailErrors.SerialNotOnLine);
        }
        ReturnedQuantity += quantity;
        ReturnedSerials = [.. ReturnedSerials, .. serials];
    }

    public void UndoReturn(decimal quantity, IReadOnlyList<string> serials)
    {
        ReturnedQuantity -= quantity;
        ReturnedSerials = ReturnedSerials.Where(s => !serials.Contains(s)).ToList();
    }
}

/// <summary>What the invoice needs to know about a product being sold (looked up by the service).</summary>
public record SaleProduct(Guid Id, string Code, string Name, string UnitName, decimal ListPrice, bool HasSerial, int WarrantyMonths);
