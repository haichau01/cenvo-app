namespace Cenvo.Modules.Cafe.Contracts;

public record IntakeTopping(Guid ProductId, string Name, decimal UnitPrice, int Quantity);

public record IntakeLine(Guid ProductId, string Name, decimal UnitPrice, int Quantity, string? Note, IReadOnlyList<IntakeTopping> Toppings);

/// <param name="CustomerLabel">Shown on the kitchen ticket and receipt, e.g. "Online · An".</param>
/// <param name="PaidInShiftId">Set when the customer already paid by transfer: the order is paid in this cashier shift.</param>
/// <param name="PaymentReference">Recorded on the transfer payment (the online order code).</param>
public record IntakeRequest(string CustomerLabel, string? Note, IReadOnlyList<IntakeLine> Lines, Guid? PaidInShiftId, string PaymentReference);

public record IntakeResult(Guid OrderId, string Code, decimal Total);

/// <summary>Where a café order stands, as a customer would ask: still being made, ready to collect, collected.</summary>
public enum CafeOrderProgress { Preparing = 1, Ready = 2, Collected = 3, Cancelled = 4 }

/// <summary>
/// Lets another source (the online shop) put a take-away order into the café: lines at the prices the customer
/// agreed to, sent to the kitchen, paid by transfer if already paid. The caller saves (one transaction) and then
/// notifies the kitchen.
/// </summary>
public interface ICafeOrderIntake
{
    Task<IntakeResult> TakeAway(Guid branchId, IntakeRequest request, CancellationToken ct);

    Task<Dictionary<Guid, CafeOrderProgress>> Progress(IReadOnlyCollection<Guid> orderIds, CancellationToken ct);
}
