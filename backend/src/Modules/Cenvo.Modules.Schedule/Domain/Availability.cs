namespace Cenvo.Modules.Schedule.Domain;

/// <summary>
/// A day someone is free to work (all day, or between two times), for managers planning the coming weeks.
/// Belongs to the person, not a branch: every branch they work at sees it.
/// </summary>
public class Availability : BaseEntity
{
    public const int MaxDaysAhead = 35;

    public Guid EmployeeId { get; set; }
    public DateOnly Date { get; set; }
    public TimeOnly? FromTime { get; set; }
    public TimeOnly? ToTime { get; set; }
    public string? Note { get; set; }

    public static Availability For(Guid employeeId, DateOnly date) => new() { EmployeeId = employeeId, Date = date };

    public void Set(TimeOnly? from, TimeOnly? to, string? note, DateOnly today)
    {
        if (Date < today || Date > today.AddDays(MaxDaysAhead)) throw new BusinessException(ScheduleErrors.AvailabilityRange);
        if (from.HasValue != to.HasValue || from >= to) throw new BusinessException(ScheduleErrors.AvailabilityTimes);
        FromTime = from;
        ToTime = to;
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
    }
}
