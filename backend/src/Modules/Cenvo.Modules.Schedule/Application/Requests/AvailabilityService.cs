namespace Cenvo.Modules.Schedule.Application.Requests;

/// <summary>Staff mark the days they are free to work; one entry per day, set again to change it.</summary>
public class AvailabilityService(AppDbContext db, ICurrentUser user)
{
    public async Task Set(AvailabilityInput input, CancellationToken ct)
    {
        var me = user.Me();
        var entry = await db.Set<Availability>().FirstOrDefaultAsync(a => a.EmployeeId == me && a.Date == input.Date, ct)
                    ?? db.Add(Availability.For(me, input.Date)).Entity;
        entry.Set(input.FromTime, input.ToTime, input.Note, VnTime.Today);
        await db.SaveRequest(ScheduleErrors.Concurrency, ct);
    }

    public async Task Clear(DateOnly date, CancellationToken ct)
    {
        var me = user.Me();
        await db.Set<Availability>().Where(a => a.EmployeeId == me && a.Date == date).ExecuteDeleteAsync(ct);
    }
}
