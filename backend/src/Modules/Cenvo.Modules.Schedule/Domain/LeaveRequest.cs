using System.ComponentModel.DataAnnotations;

namespace Cenvo.Modules.Schedule.Domain;

/// <summary>
/// Leave for one planned shift. Approving it takes the person off the shift; it is paid while the year's annual leave
/// covers the shift's hours, otherwise unpaid. The shift is copied in, since the assignment is removed.
/// </summary>
public class LeaveRequest : BaseEntity, IBranchScoped
{
    public Guid BranchId { get; set; }
    public Guid AssignmentId { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeName { get; set; } = "";
    public DateOnly Date { get; set; }
    public string ShiftName { get; set; } = "";
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public int Minutes { get; set; }
    public string Reason { get; set; } = "";
    public RequestStatus Status { get; set; } = RequestStatus.Pending;
    public bool IsPaid { get; set; }
    public string? ReviewedByName { get; set; }
    public string? ReviewNote { get; set; }
    public DateTime? ReviewedAt { get; set; }
    [Timestamp] public uint Version { get; set; }

    public static LeaveRequest For(ShiftAssignment shift, string? reason, bool isHoliday, DateTime now, int leadHours)
    {
        if (isHoliday) throw new BusinessException(ScheduleErrors.LeaveOnHoliday);
        RequestRules.EnsureInTime(shift.StartsAt, now, leadHours);
        return new LeaveRequest
        {
            BranchId = shift.BranchId, AssignmentId = shift.Id, EmployeeId = shift.EmployeeId, EmployeeName = shift.EmployeeName,
            Date = shift.Date, ShiftName = shift.ShiftName, StartsAt = shift.StartsAt, EndsAt = shift.EndsAt, Minutes = shift.Minutes,
            Reason = RequestRules.Reason(reason),
        };
    }

    /// <param name="paidMinutesLeft">The person's paid leave left this year (the shift is paid only if it fits whole).</param>
    /// <remarks>The caller removes the assignment.</remarks>
    public void Approve(Reviewer by, int paidMinutesLeft, DateTime now)
    {
        Decide(by, now);
        Status = RequestStatus.Approved;
        IsPaid = paidMinutesLeft >= Minutes;
    }

    public void Reject(Reviewer by, string? note, DateTime now)
    {
        var reason = RequestRules.Reason(note);
        Decide(by, now);
        Status = RequestStatus.Rejected;
        ReviewNote = reason;
    }

    public void Withdraw()
    {
        EnsurePending();
        Status = RequestStatus.Withdrawn;
    }

    private void Decide(Reviewer by, DateTime now)
    {
        EnsurePending();
        RequestRules.EnsureNotOwn(by, EmployeeId);
        ReviewedByName = by.Name;
        ReviewedAt = now;
    }

    private void EnsurePending()
    {
        if (Status != RequestStatus.Pending) throw new BusinessException(ScheduleErrors.NotPending);
    }
}
