namespace Cenvo.Modules.Inventory.Domain;

/// <summary>History of one serial: which document moved it, from what state. Reverted when that document is cancelled.</summary>
public class StockSerialEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SerialId { get; set; }
    /// <summary>Order of the events of one serial (1, 2, 3...).</summary>
    public int Sequence { get; set; }
    public Guid DocumentId { get; set; }
    public string DocumentCode { get; set; } = "";
    public DateTime At { get; set; }
    public SerialStatus FromStatus { get; set; }
    public Guid? FromWarehouseId { get; set; }
    public Guid FromBranchId { get; set; }
    public SerialStatus ToStatus { get; set; }
    public Guid? ToWarehouseId { get; set; }
    public bool IsReverted { get; set; }
}
