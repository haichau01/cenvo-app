namespace Cenvo.Modules.Storefront.Domain;

/// <summary>Topping on an online order line, priced at order time.</summary>
public class OnlineOrderTopping
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LineId { get; set; }
    public Guid ProductId { get; set; }
    public string Name { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
}
