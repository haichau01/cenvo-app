namespace Cenvo.Modules.Retail.Domain;

/// <summary>Fixed selling price of one product for one customer group.</summary>
public class GroupPrice
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid GroupId { get; set; }
    public Guid ProductId { get; set; }
    public decimal Price { get; set; }
}
