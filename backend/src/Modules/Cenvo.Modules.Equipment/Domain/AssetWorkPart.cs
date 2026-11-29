namespace Cenvo.Modules.Equipment.Domain;

/// <summary>A spare part taken from stock for a job. Name and cost are captured at issue time.</summary>
public class AssetWorkPart
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkId { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = "";
    /// <summary>Entry unit (null = base unit).</summary>
    public Guid? UnitId { get; set; }
    [Precision(18, 3)] public decimal Quantity { get; set; }
    [Precision(18, 3)] public decimal BaseQuantity { get; set; }
    [Precision(18, 4)] public decimal BaseUnitCost { get; set; }
    public decimal Amount { get; set; }

    public static AssetWorkPart Create(Guid productId, string productName, Guid? unitId, decimal quantity, decimal baseQuantity,
        decimal baseUnitCost)
    {
        if (quantity <= 0) throw new BusinessException(EquipmentErrors.PartQuantityMustBePositive);
        return new AssetWorkPart
        {
            ProductId = productId, ProductName = productName, UnitId = unitId, Quantity = quantity, BaseQuantity = baseQuantity,
            BaseUnitCost = baseUnitCost, Amount = Math.Round(baseQuantity * baseUnitCost, 2),
        };
    }
}
