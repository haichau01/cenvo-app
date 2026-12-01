namespace Cenvo.Modules.Cafe.Contracts;

/// <summary>A table got a new QR secret (its guests paid, or a manager replaced it): the old QR no longer works.</summary>
public record TableQrRotated(Guid TableId, Guid BranchId) : IDomainEvent;
