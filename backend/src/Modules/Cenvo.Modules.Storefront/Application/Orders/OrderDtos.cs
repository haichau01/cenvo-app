using System.Linq.Expressions;

namespace Cenvo.Modules.Storefront.Application.Orders;

// ---------- Customer (anonymous shop) ----------
public record PlaceToppingInput(Guid ProductId, int Quantity);
public record PlaceLineInput(Guid ProductId, int Quantity, string? Note, PlaceToppingInput[]? Toppings);

/// <param name="ClientRequestId">Generated once per checkout by the browser; sending it twice returns the same order.</param>
public record PlaceCafeOrderInput(
    Guid ClientRequestId, string CustomerName, string Phone, string? Note, OnlineOrderPayment Payment, PlaceLineInput[] Lines);

/// <param name="CustomerName">Optional: blank shows as "Khách" + the table name to the cashier.</param>
public record PlaceTableOrderInput(Guid ClientRequestId, string? CustomerName, PlaceLineInput[] Lines);

/// <summary>The table a guest scanned; nothing about its bill.</summary>
public record TableInfoDto(string TableName);

public record PlacedOrderDto(string Code, string TrackingToken);

public record OrderToppingDto(string Name, int Quantity);
public record OrderLineDto(string Name, int Quantity, string? Note, OrderToppingDto[] Toppings, decimal Amount);

/// <summary>What the customer needs to transfer: the QR and the same details typed out.</summary>
public record TransferDto(string BankName, string AccountNumber, string HolderName, decimal Amount, string Content, string QrPayload);

public record ShopOrderDto
{
    public required string Code { get; init; }
    public required OrderStage Stage { get; init; }
    public required DateTime PlacedAt { get; init; }
    public required string CustomerName { get; init; }
    /// <summary>Set for an order sent from a table QR (served at the table, paid at the counter with the bill).</summary>
    public string? TableName { get; init; }
    public required OnlineOrderPayment Payment { get; init; }
    public required decimal Total { get; init; }
    public required OrderLineDto[] Lines { get; init; }
    public string? RejectReason { get; init; }
    public required bool RefundDue { get; init; }
    public required bool Refunded { get; init; }
    /// <summary>Set while the shop is waiting for the customer's transfer.</summary>
    public TransferDto? Transfer { get; init; }
    public required bool CanCancel { get; init; }
}

// ---------- Staff (cashier inbox) ----------
public record RejectOnlineOrderInput(string Reason, bool MoneyReceived);

public record OnlineOrderDto
{
    public required Guid Id { get; init; }
    public required string Code { get; init; }
    public required OnlineOrderStatus Status { get; init; }
    public required OrderStage Stage { get; init; }
    public required OnlineOrderPayment Payment { get; init; }
    public required string CustomerName { get; init; }
    public string? CustomerPhone { get; init; }
    public required OnlineOrderChannel Channel { get; init; }
    public string? TableName { get; init; }
    public string? Note { get; init; }
    public required decimal Total { get; init; }
    public required DateTime PlacedAt { get; init; }
    public required OrderLineDto[] Lines { get; init; }
    public string? CafeOrderCode { get; init; }
    public string? ConfirmedByName { get; init; }
    public string? RejectReason { get; init; }
    public required bool RefundDue { get; init; }
    public DateTime? RefundedAt { get; init; }
    public string? RefundedByName { get; init; }
}

/// <summary>Projections shared by the customer and staff queries (translated to SQL).</summary>
internal static class OrderProjections
{
    public static readonly Expression<Func<OnlineOrderLine, OrderLineDto>> Line = l => new OrderLineDto(
        l.Name, l.Quantity, l.Note,
        l.Toppings.Select(t => new OrderToppingDto(t.Name, t.Quantity)).ToArray(),
        (l.UnitPrice + l.Toppings.Sum(t => t.UnitPrice * t.Quantity)) * l.Quantity);
}
