namespace Cenvo.Modules.Storefront.Domain;

public enum OnlineOrderPayment { Transfer = 1, AtCounter = 2 }

/// <summary>Pickup: ordered ahead, collected at the counter. Table: sent by the guests at a table through its QR.</summary>
public enum OnlineOrderChannel { Pickup = 1, Table = 2 }

/// <summary>
/// AwaitingTransfer (customer pays by VietQR, cashier checks the money) / Pending (pays at the counter, cashier accepts)
/// → Confirmed (a café order exists; its kitchen progress is read from it) | Rejected | Cancelled.
/// </summary>
public enum OnlineOrderStatus { AwaitingTransfer = 1, Pending = 2, Confirmed = 3, Rejected = 4, Cancelled = 5 }
