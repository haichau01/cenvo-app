namespace Cenvo.Modules.Retail.Domain;

/// <summary>A price list for a kind of buyer (khách lẻ, khách sỉ, đại lý...). Shared by every branch.</summary>
public class CustomerGroup : BaseEntity, ISoftDelete
{
    public string Name { get; set; } = "";
    public string? Note { get; set; }
    public bool IsDeleted { get; set; }
    public List<GroupPrice> Prices { get; set; } = [];

    public void Update(string name, string? note)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new BusinessException(RetailErrors.GroupNameRequired);
        Name = name.Trim();
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
    }

    /// <summary>Sets the group's price of one product; null removes it (the branch selling price applies again).</summary>
    public void SetPrice(Guid productId, decimal? price)
    {
        if (price < 0) throw new BusinessException(RetailErrors.InvalidPrice);
        var existing = Prices.FirstOrDefault(p => p.ProductId == productId);
        if (price == null)
        {
            if (existing != null) Prices.Remove(existing);
            return;
        }
        if (existing != null) existing.Price = price.Value;
        else Prices.Add(new GroupPrice { GroupId = Id, ProductId = productId, Price = price.Value });
    }
}
