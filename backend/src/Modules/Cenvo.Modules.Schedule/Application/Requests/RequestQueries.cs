using System.Linq.Expressions;

namespace Cenvo.Modules.Schedule.Application.Requests;

internal static class RequestQueries
{
    public static Reviewer AsReviewer(this ICurrentUser user) =>
        new(user.UserId ?? throw new InvalidOperationException("Signed-in user without an id."), user.FullName, user.IsInRole(Roles.Admin));

    public static Guid Me(this ICurrentUser user) => user.UserId ?? throw new InvalidOperationException("Signed-in user without an id.");

    /// <summary>
    /// A person's own requests in every branch (a person may work at two).
    /// IgnoreQueryFilters: single table, filtered by the person's own id — only their own rows.
    /// </summary>
    public static IQueryable<T> OwnedBy<T>(this AppDbContext db, Expression<Func<T, bool>> isMine) where T : class =>
        db.Set<T>().IgnoreQueryFilters().Where(isMine);

    /// <summary>
    /// How long before a shift requests must be sent, in the shift's own branch (may not be the session's branch).
    /// IgnoreQueryFilters: single row of settings, only the number is read.
    /// </summary>
    public static async Task<int> LeadHoursOf(this AppDbContext db, Guid branchId, CancellationToken ct) =>
        await db.Set<ScheduleSettings>().IgnoreQueryFilters().AsNoTracking()
            .Where(s => s.BranchId == branchId).Select(s => (int?)s.RequestLeadHours).FirstOrDefaultAsync(ct)
        ?? ScheduleSettings.DefaultRequestLeadHours;

    /// <summary>
    /// Minutes of approved paid leave per person in a year, in every branch (the allowance is per person).
    /// IgnoreQueryFilters: single table, filtered by the given people; only totals are read.
    /// </summary>
    public static async Task<Dictionary<Guid, int>> PaidLeaveUsed(this AppDbContext db, IReadOnlyCollection<Guid> employeeIds, int year,
        CancellationToken ct)
    {
        var from = new DateOnly(year, 1, 1);
        var to = new DateOnly(year, 12, 31);
        return await db.Set<LeaveRequest>().IgnoreQueryFilters().AsNoTracking()
            .Where(l => employeeIds.Contains(l.EmployeeId) && l.Status == RequestStatus.Approved && l.IsPaid
                        && l.Date >= from && l.Date <= to)
            .GroupBy(l => l.EmployeeId)
            .Select(g => new { EmployeeId = g.Key, Minutes = g.Sum(l => l.Minutes) })
            .ToDictionaryAsync(r => r.EmployeeId, r => r.Minutes, ct);
    }

    public static readonly Expression<Func<ShiftClaim, ClaimDto>> ToClaimDto = c => new ClaimDto
    {
        Id = c.Id, EmployeeId = c.EmployeeId, EmployeeName = c.EmployeeName, Date = c.Date, ShiftName = c.ShiftName,
        StartsAt = c.StartsAt, Status = c.Status, ReviewedByName = c.ReviewedByName, ReviewNote = c.ReviewNote,
    };

    public static readonly Expression<Func<ShiftSwap, SwapDto>> ToSwapDto = s => new SwapDto
    {
        Id = s.Id, FromEmployeeId = s.FromEmployeeId, FromEmployeeName = s.FromEmployeeName, Date = s.Date, ShiftName = s.ShiftName,
        StartsAt = s.StartsAt, ToEmployeeId = s.ToEmployeeId, ToEmployeeName = s.ToEmployeeName, ToDate = s.ToDate,
        ToShiftName = s.ToShiftName, Note = s.Note, Status = s.Status, ReviewedByName = s.ReviewedByName, ReviewNote = s.ReviewNote,
    };

    public static readonly Expression<Func<LeaveRequest, LeaveDto>> ToLeaveDto = l => new LeaveDto
    {
        Id = l.Id, EmployeeId = l.EmployeeId, EmployeeName = l.EmployeeName, Date = l.Date, ShiftName = l.ShiftName,
        StartsAt = l.StartsAt, Minutes = l.Minutes, Reason = l.Reason, Status = l.Status, IsPaid = l.IsPaid,
        ReviewedByName = l.ReviewedByName, ReviewNote = l.ReviewNote,
    };

    public static async Task SaveRequest(this AppDbContext db, string duplicateError, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessException(ScheduleErrors.Concurrency);
        }
        catch (DbUpdateException)
        {
            throw new BusinessException(duplicateError); // a unique index: an open request already exists
        }
    }
}
