using Cenvo.Modules.Schedule.Application.Planning;

namespace Cenvo.Modules.Schedule.Application.Requests;

/// <summary>Staff claim a shift that is short of people; the branch manager approves it into the schedule.</summary>
public class ClaimService(AppDbContext db, ICurrentUser user, IStaffDirectory staff, OverlapChecker overlaps,
    OpenShiftQueryService openShifts)
{
    public async Task<Guid> Claim(ClaimInput input, CancellationToken ct)
    {
        var branchId = user.BranchId ?? throw new BusinessException(ScheduleErrors.NoBranch);
        var me = (await staff.InBranch(branchId, role: null, ct)).FirstOrDefault(s => s.UserId == user.Me())
                 ?? throw new BusinessException(ScheduleErrors.StaffNotInBranch);
        var open = (await openShifts.Mine(ct)).FirstOrDefault(o => o.ShiftTemplateId == input.ShiftTemplateId && o.Date == input.Date)
                   ?? throw new BusinessException(ScheduleErrors.ClaimNotShort);
        if (open.Claimed) throw new BusinessException(ScheduleErrors.ClaimOpen);

        var template = await db.Set<ShiftTemplate>().FirstAsync(t => t.Id == input.ShiftTemplateId, ct);
        var claim = ShiftClaim.Create(template, me, input.Date, DateTime.UtcNow);
        db.Add(claim);
        await db.SaveRequest(ScheduleErrors.ClaimOpen, ct);
        return claim.Id;
    }

    public async Task Withdraw(Guid id, CancellationToken ct)
    {
        var me = user.Me();
        var claim = await db.OwnedBy<ShiftClaim>(c => c.Id == id && c.EmployeeId == me).FirstOrDefaultAsync(ct)
                    ?? throw new NotFoundException("đăng ký ca", id);
        claim.Withdraw();
        await db.SaveRequest(ScheduleErrors.Concurrency, ct);
    }

    /// <summary>Puts the person on the shift, with the same checks as planning by hand (overlaps in any branch).</summary>
    public async Task Approve(Guid id, CancellationToken ct)
    {
        var claim = await Find(id, ct);
        var now = DateTime.UtcNow;
        claim.Approve(user.AsReviewer(), now);
        var template = await db.Set<ShiftTemplate>().FirstOrDefaultAsync(t => t.Id == claim.ShiftTemplateId, ct)
                       ?? throw new BusinessException(ScheduleErrors.TemplateInactive);
        var employee = (await staff.InBranch(claim.BranchId, role: null, ct)).FirstOrDefault(s => s.UserId == claim.EmployeeId)
                       ?? throw new BusinessException(ScheduleErrors.StaffNotInBranch);

        var assignment = ShiftAssignment.Create(template, employee, claim.Date, VnTime.Today);
        assignment.BranchId = claim.BranchId; // the claim's branch, also when the owner reviews with no branch selected
        await overlaps.EnsureFree(assignment, [], ct);
        db.Add(assignment);
        await db.SaveRequest(ScheduleErrors.AlreadyAssigned, ct);
    }

    public async Task Reject(Guid id, RejectRequestInput input, CancellationToken ct)
    {
        var claim = await Find(id, ct);
        claim.Reject(user.AsReviewer(), input.Reason, DateTime.UtcNow);
        await db.SaveRequest(ScheduleErrors.Concurrency, ct);
    }

    private async Task<ShiftClaim> Find(Guid id, CancellationToken ct) =>
        await db.Set<ShiftClaim>().FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw new NotFoundException("đăng ký ca", id);
}
