namespace Cenvo.Modules.Inventory.Domain;

public enum SerialStatus
{
    InStock = 1,
    /// <summary>Shipped by a transfer, not yet received by the destination.</summary>
    InTransit = 2,
    Sold = 3,
    /// <summary>Written off or used internally.</summary>
    Disposed = 4,
    /// <summary>Its receipt was cancelled: the unit never really entered stock (the serial may be received again).</summary>
    Voided = 5,
}

/// <summary>
/// One serial-tracked unit and where it is now. Unique per product across the chain. Every change is a
/// <see cref="StockSerialEvent"/> naming the stock document that made it, so cancelling a document reverts exactly its own
/// changes (and refuses when a later document already moved the unit).
/// </summary>
public class StockSerial : BaseEntity, IBranchScoped
{
    public const int MaxLength = 100;

    /// <summary>Branch that holds the unit now (the destination branch once a transfer is received).</summary>
    public Guid BranchId { get; set; }
    public Guid ProductId { get; set; }
    public string SerialNo { get; set; } = "";
    public SerialStatus Status { get; set; }
    /// <summary>Warehouse holding the unit (null while in transit or after it left stock).</summary>
    public Guid? WarehouseId { get; set; }
    public string LastDocumentCode { get; set; } = "";
    public List<StockSerialEvent> Events { get; set; } = [];

    /// <summary>Trimmed, upper case — how serials are stored and compared.</summary>
    public static string Normalize(string serial) => serial.Trim().ToUpperInvariant();

    public static StockSerial Receive(Guid branchId, Guid productId, string serialNo, Guid warehouseId, StockDocument doc, DateTime now)
    {
        var serial = new StockSerial { BranchId = branchId, ProductId = productId, SerialNo = serialNo, Status = SerialStatus.Voided };
        serial.MoveTo(SerialStatus.InStock, warehouseId, branchId, doc, now);
        return serial;
    }

    public void MoveTo(SerialStatus status, Guid? warehouseId, Guid branchId, StockDocument doc, DateTime now)
    {
        Events.Add(new StockSerialEvent
        {
            SerialId = Id, DocumentId = doc.Id, DocumentCode = doc.Code, At = now, Sequence = Events.Count + 1,
            FromStatus = Status, FromWarehouseId = WarehouseId, FromBranchId = BranchId, ToStatus = status, ToWarehouseId = warehouseId,
        });
        Status = status;
        WarehouseId = warehouseId;
        BranchId = branchId;
        LastDocumentCode = doc.Code;
    }

    /// <summary>Undoes the changes <paramref name="documentId"/> made, newest first. Events must be loaded.</summary>
    public void Revert(Guid documentId)
    {
        var active = Events.Where(e => !e.IsReverted).OrderByDescending(e => e.Sequence).ToList();
        foreach (var e in active.TakeWhile(e => e.DocumentId == documentId))
        {
            Status = e.FromStatus;
            WarehouseId = e.FromWarehouseId;
            BranchId = e.FromBranchId;
            e.IsReverted = true;
        }
        if (Events.Any(e => e.DocumentId == documentId && !e.IsReverted))
            throw new BusinessException(InventoryErrors.SerialMovedLater(SerialNo, LastDocumentCode));
        LastDocumentCode = Events.Where(e => !e.IsReverted).OrderByDescending(e => e.Sequence)
            .Select(e => e.DocumentCode).FirstOrDefault() ?? "";
    }
}
