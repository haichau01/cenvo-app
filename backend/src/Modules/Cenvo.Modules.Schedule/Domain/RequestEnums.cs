namespace Cenvo.Modules.Schedule.Domain;

/// <summary>Claims of short shifts and leave requests: the manager decides; the person can withdraw while pending.</summary>
public enum RequestStatus { Pending = 1, Approved = 2, Rejected = 3, Withdrawn = 4 }

/// <summary>A swap needs the colleague's yes first, then the manager's.</summary>
public enum SwapStatus { AwaitingPeer = 1, AwaitingManager = 2, Approved = 3, Declined = 4, Rejected = 5, Withdrawn = 6 }

/// <summary>Who decided a request (the reviewer's id and name, snapshotted).</summary>
public record Reviewer(Guid UserId, string Name, bool IsOwner);
