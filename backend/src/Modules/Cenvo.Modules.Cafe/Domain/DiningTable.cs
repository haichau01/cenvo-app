namespace Cenvo.Modules.Cafe.Domain;

public class DiningTable : BaseEntity, IBranchScoped, ISoftDelete
{
    public Guid BranchId { get; set; }
    public Guid AreaId { get; set; }
    public string Name { get; set; } = "";
    public int Seats { get; set; } = 4;
    public int SortOrder { get; set; }
    public bool IsDeleted { get; set; }
    /// <summary>Secret in the table's QR link: guests who scan it may send orders for the cashier to approve.
    /// Replaced once the table's guests have paid, so an old photo of the QR stops working.</summary>
    public string QrToken { get; private set; } = SecureToken.New();

    /// <summary>Issues a new QR secret; requests still waiting under the old one are turned down (see the event).</summary>
    public void RotateQr()
    {
        QrToken = SecureToken.New();
        Raise(new TableQrRotated(Id, BranchId));
    }

    public void Update(Guid areaId, string name, int seats, int sortOrder)
    {
        AreaId = areaId;
        Name = name.Trim();
        Seats = seats;
        SortOrder = sortOrder;
    }
}
