using System.ComponentModel.DataAnnotations;

namespace Cenvo.Modules.Schedule.Domain;

/// <summary>
/// One person gives a shift to a colleague, or exchanges it for one of theirs (same branch). The colleague accepts,
/// then the branch manager approves; only then does the schedule change. The shifts are copied in for display.
/// </summary>
public class ShiftSwap : BaseEntity, IBranchScoped
{
    public Guid BranchId { get; set; }
    public Guid AssignmentId { get; set; }
    public Guid FromEmployeeId { get; set; }
    public string FromEmployeeName { get; set; } = "";
    public DateOnly Date { get; set; }
    public string ShiftName { get; set; } = "";
    public DateTime StartsAt { get; set; }
    public Guid ToEmployeeId { get; set; }
    public string ToEmployeeName { get; set; } = "";
    /// <summary>The colleague's shift taken in exchange; null = a give-away.</summary>
    public Guid? ToAssignmentId { get; set; }
    public DateOnly? ToDate { get; set; }
    public string? ToShiftName { get; set; }
    public DateTime? ToStartsAt { get; set; }
    public string? Note { get; set; }
    public SwapStatus Status { get; set; } = SwapStatus.AwaitingPeer;
    public string? ReviewedByName { get; set; }
    public string? ReviewNote { get; set; }
    public DateTime? ReviewedAt { get; set; }
    [Timestamp] public uint Version { get; set; }

    public bool IsOpen => Status is SwapStatus.AwaitingPeer or SwapStatus.AwaitingManager;

    public static ShiftSwap Propose(ShiftAssignment mine, StaffMember colleague, ShiftAssignment? theirs, string? note,
        DateTime now, int leadHours)
    {
        if (colleague.UserId == mine.EmployeeId) throw new BusinessException(ScheduleErrors.SwapWithSelf);
        if (theirs != null && (theirs.EmployeeId != colleague.UserId || theirs.BranchId != mine.BranchId))
            throw new BusinessException(ScheduleErrors.SwapPeerShift);
        RequestRules.EnsureInTime(mine.StartsAt, now, leadHours);
        if (theirs != null) RequestRules.EnsureInTime(theirs.StartsAt, now, leadHours);
        return new ShiftSwap
        {
            BranchId = mine.BranchId, AssignmentId = mine.Id, FromEmployeeId = mine.EmployeeId, FromEmployeeName = mine.EmployeeName,
            Date = mine.Date, ShiftName = mine.ShiftName, StartsAt = mine.StartsAt,
            ToEmployeeId = colleague.UserId, ToEmployeeName = colleague.FullName,
            ToAssignmentId = theirs?.Id, ToDate = theirs?.Date, ToShiftName = theirs?.ShiftName, ToStartsAt = theirs?.StartsAt,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
        };
    }

    public void Accept(Guid by)
    {
        EnsurePeer(by);
        Status = SwapStatus.AwaitingManager;
    }

    public void Decline(Guid by)
    {
        EnsurePeer(by);
        Status = SwapStatus.Declined;
    }

    /// <remarks>The caller moves the people between the shifts (overlap checks included).</remarks>
    public void Approve(Reviewer by, DateTime now)
    {
        var firstStart = ToStartsAt is { } other && other < StartsAt ? other : StartsAt;
        if (firstStart <= now) throw new BusinessException(ScheduleErrors.ShiftStarted);
        EnsureAwaitingManager(by, now);
        Status = SwapStatus.Approved;
    }

    public void Reject(Reviewer by, string? note, DateTime now)
    {
        var reason = RequestRules.Reason(note);
        EnsureAwaitingManager(by, now);
        Status = SwapStatus.Rejected;
        ReviewNote = reason;
    }

    public void Withdraw()
    {
        if (!IsOpen) throw new BusinessException(ScheduleErrors.NotPending);
        Status = SwapStatus.Withdrawn;
    }

    private void EnsurePeer(Guid by)
    {
        if (Status != SwapStatus.AwaitingPeer) throw new BusinessException(ScheduleErrors.NotPending);
        if (by != ToEmployeeId) throw new BusinessException(ScheduleErrors.NotYourShift);
    }

    private void EnsureAwaitingManager(Reviewer by, DateTime now)
    {
        if (Status != SwapStatus.AwaitingManager) throw new BusinessException(ScheduleErrors.NotPending);
        RequestRules.EnsureNotOwn(by, FromEmployeeId, ToEmployeeId);
        ReviewedByName = by.Name;
        ReviewedAt = now;
    }
}
