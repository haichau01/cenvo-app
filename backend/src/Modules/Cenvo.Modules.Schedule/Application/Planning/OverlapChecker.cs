namespace Cenvo.Modules.Schedule.Application.Planning;

/// <summary>Nobody is on two shifts at once (in any branch), nor twice on the same shift of a day.</summary>
public class OverlapChecker(AppDbContext db, IBranchDirectory branches)
{
    /// <param name="candidate">The shift with the person it is (about to be) given to.</param>
    /// <param name="ignoring">Assignments moving away from people in the same change (a swap), besides the candidate.</param>
    public async Task EnsureFree(ShiftAssignment candidate, IReadOnlyCollection<Guid> ignoring, CancellationToken ct)
    {
        var skip = ignoring.Append(candidate.Id).ToList();
        var theirs = db.OfEmployeesInAllBranches([candidate.EmployeeId]).Where(a => !skip.Contains(a.Id));
        if (await theirs.AnyAsync(a => a.Date == candidate.Date && a.ShiftTemplateId == candidate.ShiftTemplateId, ct))
            throw new BusinessException(ScheduleErrors.AlreadyAssigned);

        var clash = await theirs.Between(candidate.StartsAt, candidate.EndsAt)
            .Select(a => new { a.ShiftName, a.Date, a.BranchId })
            .FirstOrDefaultAsync(ct);
        if (clash == null) return;

        var branch = await branches.Contact(clash.BranchId, ct);
        throw new BusinessException(ScheduleErrors.Overlap(candidate.EmployeeName, clash.ShiftName, clash.Date, branch?.Name ?? "chi nhánh khác"));
    }
}
