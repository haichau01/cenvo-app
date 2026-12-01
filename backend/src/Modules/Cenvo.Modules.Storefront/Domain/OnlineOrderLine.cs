namespace Cenvo.Modules.Storefront.Domain;

/// <summary>One drink as ordered online: name and prices captured at order time (what the customer agreed to pay).</summary>
public class OnlineOrderLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public Guid ProductId { get; set; }
    public string Name { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public string? Note { get; set; }
    public List<OnlineOrderTopping> Toppings { get; set; } = [];

    /// <summary>Same formula as a café order line, so the café order created from it totals the same.</summary>
    public decimal Amount => (UnitPrice + Toppings.Sum(t => t.UnitPrice * t.Quantity)) * Quantity;
}
