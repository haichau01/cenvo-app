namespace Cenvo.Modules.CarWash.Contracts;

/// <remarks>Built in SQL → init properties.</remarks>
public record EarnedCommission
{
    public required Guid UserId { get; init; }
    public required int TicketCount { get; init; }
    public required decimal Amount { get; init; }
}

/// <summary>One washer's share of a ticket that was cancelled after it was washed.</summary>
public record CancelledCommission
{
    public required Guid UserId { get; init; }
    public required string TicketCode { get; init; }
    public required decimal Amount { get; init; }
    public required DateTime CompletedAt { get; init; }
    public required DateTime CancelledAt { get; init; }
}

/// <summary>Wash commission for payroll, in every branch the current user can see.</summary>
public interface IWashCommissions
{
    /// <summary>Commission of tickets completed in [<paramref name="fromUtc"/>, <paramref name="toUtc"/>) and not cancelled.</summary>
    Task<List<EarnedCommission>> Earned(DateTime fromUtc, DateTime toUtc, CancellationToken ct);

    /// <summary>
    /// Shares of tickets completed in [<paramref name="completedFromUtc"/>, <paramref name="completedToUtc"/>)
    /// and cancelled in [<paramref name="cancelledFromUtc"/>, <paramref name="cancelledToUtc"/>).
    /// </summary>
    Task<List<CancelledCommission>> Cancelled(DateTime completedFromUtc, DateTime completedToUtc,
        DateTime cancelledFromUtc, DateTime cancelledToUtc, CancellationToken ct);
}
