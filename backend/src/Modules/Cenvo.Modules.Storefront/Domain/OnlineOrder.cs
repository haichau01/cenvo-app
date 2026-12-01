namespace Cenvo.Modules.Storefront.Domain;

/// <summary>A priced item the customer picked, ready to become an order line.</summary>
public record PricedItem(Guid ProductId, string Name, decimal Price);

public record PricedLine(PricedItem Item, int Quantity, string? Note, IReadOnlyList<(PricedItem Topping, int Quantity)> Toppings);

/// <summary>
/// An order a customer placed on the shop. It is a request only: no stock and no money is recorded here.
/// When a cashier confirms it, the café order (stock, payment, kitchen) is created and linked.
/// </summary>
public class OnlineOrder : BaseEntity, IBranchScoped
{
    public const string CodePrefix = "DH";
    public const int MaxLines = 20;
    public const int MaxQuantity = 20;
    public const int MaxToppingKinds = 5;
    public const int MaxToppingQuantity = 3;
    public const int MaxNoteLength = 200;
    public const int MaxNameLength = 60;
    /// <summary>Shown as who turned an order down when nobody did by hand.</summary>
    private const string SystemName = "Hệ thống";

    public Guid BranchId { get; set; }
    public string Code { get; private set; } = "";
    /// <summary>Secret in the customer's tracking link (128-bit random); the only way to read the order anonymously.</summary>
    public string TrackingToken { get; private set; } = "";
    /// <summary>Sent by the customer's browser once per checkout: a double tap returns the first order instead of a second.</summary>
    public Guid ClientRequestId { get; private set; }
    public OnlineOrderChannel Channel { get; private set; } = OnlineOrderChannel.Pickup;
    /// <summary>Table orders: the table whose QR was scanned, and its name at that time.</summary>
    public Guid? TableId { get; private set; }
    public string? TableName { get; private set; }
    public string CustomerName { get; private set; } = "";
    /// <summary>Required for pickup (the shop calls when needed); guests at a table need not give one.</summary>
    public string? CustomerPhone { get; private set; }
    public string? Note { get; private set; }
    public OnlineOrderPayment Payment { get; private set; }
    public OnlineOrderStatus Status { get; private set; }
    public decimal Total { get; private set; }
    public DateTime PlacedAt { get; private set; }
    public Guid? CafeOrderId { get; private set; }
    public string? CafeOrderCode { get; private set; }
    public DateTime? ConfirmedAt { get; private set; }
    public string? ConfirmedByName { get; private set; }
    public DateTime? RejectedAt { get; private set; }
    public string? RejectReason { get; private set; }
    public string? RejectedByName { get; private set; }
    /// <summary>The customer had paid by transfer when the order was turned down: the money must go back.</summary>
    public bool RefundDue { get; private set; }
    public DateTime? RefundedAt { get; private set; }
    public string? RefundedByName { get; private set; }
    public DateTime? CancelledAt { get; private set; }
    public List<OnlineOrderLine> Lines { get; private set; } = [];
    [System.ComponentModel.DataAnnotations.Timestamp] public uint Version { get; set; }

    public bool AwaitsCashier => Status is OnlineOrderStatus.AwaitingTransfer or OnlineOrderStatus.Pending;

    public bool IsTableOrder => Channel == OnlineOrderChannel.Table;

    /// <summary>Ordered ahead for pickup; paid at the counter or by transfer right away.</summary>
    public static OnlineOrder Place(string code, string trackingToken, Guid clientRequestId, string customerName, string phone,
        string? note, OnlineOrderPayment payment, IReadOnlyList<PricedLine> lines, DateTime now)
    {
        var name = customerName.Trim();
        if (name.Length is 0 or > MaxNameLength) throw new BusinessException(StorefrontErrors.NameRequired);
        var order = New(code, trackingToken, clientRequestId, name, note, lines, now);
        order.CustomerPhone = phone;
        order.Payment = payment;
        order.Status = payment == OnlineOrderPayment.Transfer ? OnlineOrderStatus.AwaitingTransfer : OnlineOrderStatus.Pending;
        return order;
    }

    /// <summary>Sent from a table's QR: waits for the cashier, then joins the table's bill, paid at the counter as usual.</summary>
    public static OnlineOrder PlaceAtTable(string code, string trackingToken, Guid clientRequestId, Guid tableId, string tableName,
        string? customerName, IReadOnlyList<PricedLine> lines, DateTime now)
    {
        var name = string.IsNullOrWhiteSpace(customerName) ? GuestAt(tableName) : customerName.Trim();
        if (name.Length > MaxNameLength) throw new BusinessException(StorefrontErrors.NameTooLong);
        var order = New(code, trackingToken, clientRequestId, name, note: null, lines, now);
        order.Channel = OnlineOrderChannel.Table;
        order.TableId = tableId;
        order.TableName = tableName;
        order.Payment = OnlineOrderPayment.AtCounter;
        order.Status = OnlineOrderStatus.Pending;
        return order;
    }

    private static string GuestAt(string tableName)
    {
        var guest = $"Khách {tableName}";
        return guest.Length > MaxNameLength ? guest[..MaxNameLength] : guest;
    }

    private static OnlineOrder New(string code, string trackingToken, Guid clientRequestId, string name, string? note,
        IReadOnlyList<PricedLine> lines, DateTime now)
    {
        var text = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (text?.Length > MaxNoteLength) throw new BusinessException(StorefrontErrors.NoteTooLong);
        if (lines.Count == 0) throw new BusinessException(StorefrontErrors.EmptyCart);
        if (lines.Count > MaxLines) throw new BusinessException(StorefrontErrors.TooManyLines);

        var order = new OnlineOrder
        {
            Code = code, TrackingToken = trackingToken, ClientRequestId = clientRequestId, CustomerName = name, Note = text, PlacedAt = now,
        };
        foreach (var line in lines) order.Lines.Add(NewLine(order.Id, line));
        order.Total = order.Lines.Sum(l => l.Amount);
        return order;
    }

    /// <summary>The cashier took the order (and, for a transfer, saw the money): the café order now exists.</summary>
    public void Confirm(Guid cafeOrderId, string cafeOrderCode, string byName, DateTime now)
    {
        EnsureAwaitsCashier();
        Status = OnlineOrderStatus.Confirmed;
        CafeOrderId = cafeOrderId;
        CafeOrderCode = cafeOrderCode;
        ConfirmedAt = now;
        ConfirmedByName = byName;
    }

    /// <param name="moneyReceived">For a transfer order: the money did arrive, so it must be refunded.</param>
    public void Reject(string reason, bool moneyReceived, string byName, DateTime now)
    {
        EnsureAwaitsCashier();
        if (string.IsNullOrWhiteSpace(reason)) throw new BusinessException(StorefrontErrors.RejectReasonRequired);
        Status = OnlineOrderStatus.Rejected;
        RejectReason = reason.Trim();
        RejectedAt = now;
        RejectedByName = byName;
        RefundDue = Payment == OnlineOrderPayment.Transfer && moneyReceived;
    }

    /// <summary>The table's guests paid (its QR changed) before this request was approved: it must not land on the next bill.</summary>
    public void TurnDownAfterTablePaid(DateTime now) =>
        Reject(StorefrontErrors.TablePaidBeforeApproval, moneyReceived: false, SystemName, now);

    public void MarkRefunded(string byName, DateTime now)
    {
        if (!RefundDue || RefundedAt != null) throw new BusinessException(StorefrontErrors.NoRefundDue);
        RefundedAt = now;
        RefundedByName = byName;
    }

    /// <summary>The customer may cancel only while nobody has acted and no money is involved (pay at the counter).</summary>
    public void CancelByCustomer(DateTime now)
    {
        if (Status != OnlineOrderStatus.Pending) throw new BusinessException(StorefrontErrors.CannotCancel);
        Status = OnlineOrderStatus.Cancelled;
        CancelledAt = now;
    }

    private void EnsureAwaitsCashier()
    {
        if (!AwaitsCashier) throw new BusinessException(StorefrontErrors.NotAwaitingAction);
    }

    private static OnlineOrderLine NewLine(Guid orderId, PricedLine line)
    {
        if (line.Quantity is < 1 or > MaxQuantity) throw new BusinessException(StorefrontErrors.InvalidQuantity);
        if (line.Toppings.Count > MaxToppingKinds || line.Toppings.Any(t => t.Quantity is < 1 or > MaxToppingQuantity))
            throw new BusinessException(StorefrontErrors.TooManyToppings);
        var note = string.IsNullOrWhiteSpace(line.Note) ? null : line.Note.Trim();
        if (note?.Length > MaxNoteLength) throw new BusinessException(StorefrontErrors.NoteTooLong);

        var created = new OnlineOrderLine
        {
            OrderId = orderId, ProductId = line.Item.ProductId, Name = line.Item.Name, UnitPrice = line.Item.Price,
            Quantity = line.Quantity, Note = note,
        };
        created.Toppings.AddRange(line.Toppings.Select(t => new OnlineOrderTopping
        {
            LineId = created.Id, ProductId = t.Topping.ProductId, Name = t.Topping.Name, UnitPrice = t.Topping.Price, Quantity = t.Quantity,
        }));
        return created;
    }
}
