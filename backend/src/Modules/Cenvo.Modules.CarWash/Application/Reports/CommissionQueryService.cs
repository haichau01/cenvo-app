namespace Cenvo.Modules.CarWash.Application.Reports;

/// <summary>Commission earned per washer (by completion date, Vietnam time). Cancelled tickets earn nothing.</summary>
public class CommissionQueryService(AppDbContext db) : IWashCommissions
{
    /// <summary>A chain's month of wash shares fits well under this.</summary>
    public const int MaxRows = 50000;

    public async Task<CommissionReport> Summary(DateOnly from, DateOnly to, CancellationToken ct)
    {
        var fromUtc = VnTime.StartOfDayUtc(from);
        var toUtc = VnTime.StartOfDayUtc(to.AddDays(1));

        var staff = await (from member in EarnedShares(fromUtc, toUtc)
                           group member by member.UserId into byStaff
                           orderby byStaff.Sum(m => m.Commission) descending
                           select new StaffCommissionDto
                           {
                               UserId = byStaff.Key,
                               FullName = byStaff.Max(m => m.FullName)!, // same person; a renamed account keeps one row
                               TicketCount = byStaff.Count(),
                               Commission = byStaff.Sum(m => m.Commission),
                           })
            .Take(Limits.MaxListSize)
            .ToListAsync(ct);
        return new CommissionReport(From: from, To: to, Total: staff.Sum(s => s.Commission), Staff: staff);
    }

    public Task<List<EarnedCommission>> Earned(DateTime fromUtc, DateTime toUtc, CancellationToken ct) =>
        (from member in EarnedShares(fromUtc, toUtc)
         group member by member.UserId into byStaff
         select new EarnedCommission
         {
             UserId = byStaff.Key,
             TicketCount = byStaff.Count(),
             Amount = byStaff.Sum(m => m.Commission),
         })
        .Take(MaxRows)
        .ToListAsync(ct);

    public Task<List<CancelledCommission>> Cancelled(DateTime completedFromUtc, DateTime completedToUtc,
        DateTime cancelledFromUtc, DateTime cancelledToUtc, CancellationToken ct) =>
        (from member in db.Set<WashTicketStaff>().AsNoTracking()
         join ticket in db.Set<WashTicket>() on member.TicketId equals ticket.Id // branch filter comes from WashTicket
         where ticket.Status == WashStatus.Cancelled
               && ticket.CancelledAt >= cancelledFromUtc && ticket.CancelledAt < cancelledToUtc
               && ticket.CompletedAt >= completedFromUtc && ticket.CompletedAt < completedToUtc
               && member.Commission > 0
         orderby ticket.CancelledAt
         select new CancelledCommission
         {
             UserId = member.UserId,
             TicketCode = ticket.Code,
             Amount = member.Commission,
             CompletedAt = ticket.CompletedAt!.Value,
             CancelledAt = ticket.CancelledAt!.Value,
         })
        .Take(MaxRows)
        .ToListAsync(ct);

    /// <summary>Washers' shares of tickets completed in [from, to) and not cancelled.</summary>
    private IQueryable<WashTicketStaff> EarnedShares(DateTime fromUtc, DateTime toUtc) =>
        from member in db.Set<WashTicketStaff>().AsNoTracking()
        join ticket in db.Set<WashTicket>() on member.TicketId equals ticket.Id // branch filter comes from WashTicket
        where ticket.CompletedAt >= fromUtc && ticket.CompletedAt < toUtc && ticket.Status != WashStatus.Cancelled
        select member;
}
