using System.ComponentModel.DataAnnotations;

namespace Cenvo.Modules.Schedule.Domain;

/// <summary>Someone asks to take a shift that is short of people; the branch manager approves it into the schedule.</summary>
public class ShiftClaim : BaseEntity, IBranchScoped
{
    public Guid BranchId { get; set; }
    public Guid ShiftTemplateId { get; set; }
    public DateOnly Date { get; set; }
    public string ShiftName { get; set; } = "";
    public DateTime StartsAt { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeName { get; set; } = "";
    public RequestStatus Status { get; set; } = RequestStatus.Pending;
    public string? ReviewedByName { get; set; }
    public string? ReviewNote { get; set; }
    public DateTime? ReviewedAt { get; set; }
    [Timestamp] public uint Version { get; set; }

    public static ShiftClaim Create(ShiftTemplate template, StaffMember employee, DateOnly date, DateTime now)
    {
        var window = ShiftWindow.On(date, template.StartTime, template.EndTime);
        if (window.StartUtc <= now) throw new BusinessException(ScheduleErrors.ShiftStarted);
        return new ShiftClaim
        {
            ShiftTemplateId = template.Id, Date = date, ShiftName = template.Name, StartsAt = window.StartUtc,
            EmployeeId = employee.UserId, EmployeeName = employee.FullName,
        };
    }

    /// <summary>The caller then puts the person on the shift (overlap checks included).</summary>
    public void Approve(Reviewer by, DateTime now)
    {
        if (StartsAt <= now) throw new BusinessException(ScheduleErrors.ShiftStarted);
        Decide(by, now);
        Status = RequestStatus.Approved;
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
