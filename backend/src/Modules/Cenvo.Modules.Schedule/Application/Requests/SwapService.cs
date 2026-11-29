using Cenvo.Modules.Schedule.Application.Planning;

namespace Cenvo.Modules.Schedule.Application.Requests;

/// <summary>Give a shift to a colleague or exchange it: the colleague accepts, then the branch manager approves.</summary>
public class SwapService(AppDbContext db, ICurrentUser user, IStaffDirectory staff, OverlapChecker overlaps)
{
    public async Task<Guid> Propose(SwapInput input, CancellationToken ct)
    {
        var me = user.Me();
        var mine = await db.OwnedBy<ShiftAssignment>(a => a.Id == input.AssignmentId && a.EmployeeId == me).AsNoTracking()
                       .FirstOrDefaultAsync(ct) ?? throw new BusinessException(ScheduleErrors.NotYourShift);
        var colleague = (await staff.InBranch(mine.BranchId, role: null, ct)).FirstOrDefault(s => s.UserId == input.ToEmployeeId)
                        ?? throw new BusinessException(ScheduleErrors.StaffNotInBranch);
        // IgnoreQueryFilters: one row of the colleague, checked to be in the same branch by ShiftSwap.Propose; only its time is copied.
        var theirs = input.ToAssignmentId is { } theirId
            ? await db.OwnedBy<ShiftAssignment>(a => a.Id == theirId && a.EmployeeId == colleague.UserId).AsNoTracking()
                  .FirstOrDefaultAsync(ct) ?? throw new BusinessException(ScheduleErrors.SwapPeerShift)
            : null;

        var swap = ShiftSwap.Propose(mine, colleague, theirs, input.Note, DateTime.UtcNow, await db.LeadHoursOf(mine.BranchId, ct));
        db.Add(swap);
        await db.SaveRequest(ScheduleErrors.SwapOpen, ct); // one open swap per shift
        return swap.Id;
    }

    public Task Accept(Guid id, CancellationToken ct) => AsColleague(id, (swap, me) => swap.Accept(me), ct);

    public Task Decline(Guid id, CancellationToken ct) => AsColleague(id, (swap, me) => swap.Decline(me), ct);

    public async Task Withdraw(Guid id, CancellationToken ct)
    {
        var me = user.Me();
        var swap = await db.OwnedBy<ShiftSwap>(s => s.Id == id && s.FromEmployeeId == me).FirstOrDefaultAsync(ct)
                   ?? throw new NotFoundException("yêu cầu đổi ca", id);
        swap.Withdraw();
        await db.SaveRequest(ScheduleErrors.Concurrency, ct);
    }

    /// <summary>Moves the people between the shifts, checking neither ends up on two shifts at once.</summary>
    public async Task Approve(Guid id, CancellationToken ct)
    {
        var swap = await Find(id, ct);
        var now = DateTime.UtcNow;
        swap.Approve(user.AsReviewer(), now);
        var people = await staff.InBranch(swap.BranchId, role: null, ct);
        var from = people.FirstOrDefault(s => s.UserId == swap.FromEmployeeId) ?? throw new BusinessException(ScheduleErrors.StaffNotInBranch);
        var to = people.FirstOrDefault(s => s.UserId == swap.ToEmployeeId) ?? throw new BusinessException(ScheduleErrors.StaffNotInBranch);
        var mine = await Shift(swap.AssignmentId, from.UserId, ct);
        var theirs = swap.ToAssignmentId is { } theirId ? await Shift(theirId, to.UserId, ct) : null;

        mine.Reassign(to, now);
        theirs?.Reassign(from, now);
        await overlaps.EnsureFree(mine, theirs == null ? [] : [theirs.Id], ct);
        if (theirs != null) await overlaps.EnsureFree(theirs, [mine.Id], ct);
        await db.SaveRequest(ScheduleErrors.AlreadyAssigned, ct);
    }

    public async Task Reject(Guid id, RejectRequestInput input, CancellationToken ct)
    {
        var swap = await Find(id, ct);
        swap.Reject(user.AsReviewer(), input.Reason, DateTime.UtcNow);
        await db.SaveRequest(ScheduleErrors.Concurrency, ct);
    }

    private async Task AsColleague(Guid id, Action<ShiftSwap, Guid> answer, CancellationToken ct)
    {
        var me = user.Me();
        var swap = await db.OwnedBy<ShiftSwap>(s => s.Id == id && s.ToEmployeeId == me).FirstOrDefaultAsync(ct)
                   ?? throw new NotFoundException("yêu cầu đổi ca", id);
        answer(swap, me);
        await db.SaveRequest(ScheduleErrors.Concurrency, ct);
    }

    /// <summary>The shift as it stands now: still planned and still that person's (the manager may have changed it meanwhile).</summary>
    private async Task<ShiftAssignment> Shift(Guid id, Guid employeeId, CancellationToken ct) =>
        await db.Set<ShiftAssignment>().FirstOrDefaultAsync(a => a.Id == id && a.EmployeeId == employeeId, ct)
        ?? throw new BusinessException(ScheduleErrors.ShiftGone);

    private async Task<ShiftSwap> Find(Guid id, CancellationToken ct) =>
        await db.Set<ShiftSwap>().FirstOrDefaultAsync(s => s.Id == id, ct) ?? throw new NotFoundException("yêu cầu đổi ca", id);
}
