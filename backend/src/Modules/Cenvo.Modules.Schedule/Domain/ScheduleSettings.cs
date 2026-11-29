namespace Cenvo.Modules.Schedule.Domain;

/// <summary>Scheduling limits of a branch; defaults until a manager saves them.</summary>
public class ScheduleSettings : BaseEntity, IBranchScoped
{
    /// <summary>The Labour Code cap on normal + overtime hours per week; above it the grid warns.</summary>
    public const int DefaultMaxWeeklyHours = 48;

    public Guid BranchId { get; set; }
    public const int DefaultRequestLeadHours = 24;

    public int MaxWeeklyHours { get; set; } = DefaultMaxWeeklyHours;
    /// <summary>How long before a shift swaps and leave must be sent.</summary>
    public int RequestLeadHours { get; set; } = DefaultRequestLeadHours;

    public void Update(int maxWeeklyHours, int requestLeadHours)
    {
        if (maxWeeklyHours is < 1 or > 168) throw new BusinessException(ScheduleErrors.InvalidMaxWeeklyHours);
        if (requestLeadHours is < 0 or > 168) throw new BusinessException(ScheduleErrors.InvalidLeadHours);
        MaxWeeklyHours = maxWeeklyHours;
        RequestLeadHours = requestLeadHours;
    }
}
