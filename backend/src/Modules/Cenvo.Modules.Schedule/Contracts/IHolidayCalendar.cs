namespace Cenvo.Modules.Schedule.Contracts;

/// <summary>Public holidays (kept by attendance), so leave is not taken on a day that is paid anyway.</summary>
public interface IHolidayCalendar
{
    Task<HashSet<DateOnly>> Between(DateOnly from, DateOnly to, CancellationToken ct);
}
