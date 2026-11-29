namespace Cenvo.Modules.Retail.Application.Cash;

public record CashEntryDto
{
    public required Guid Id { get; init; }
    public required string Code { get; init; }
    public required DateTime At { get; init; }
    public required CashFund Fund { get; init; }
    public required CashDirection Direction { get; init; }
    public required CashCategory Category { get; init; }
    public required decimal Amount { get; init; }
    public string? PartnerName { get; init; }
    public string? RefType { get; init; }
    public Guid? RefId { get; init; }
    public string? RefCode { get; init; }
    public string? Note { get; init; }
    public required string CreatedByName { get; init; }
    public required DocumentStatus Status { get; init; }
    public string? CancelReason { get; init; }
}

/// <summary>Fund at a glance: balance before the period, money in/out during it, balance after.</summary>
public record FundSummaryDto
{
    public required CashFund Fund { get; init; }
    public required decimal Opening { get; init; }
    public required decimal In { get; init; }
    public required decimal Out { get; init; }
    public decimal Closing => Opening + In - Out;
}

public record CashbookDto(List<FundSummaryDto> Funds, List<CashEntryDto> Entries);

public class CashbookQueryService(AppDbContext db)
{
    public async Task<CashbookDto> Get(DateOnly from, DateOnly to, CashFund? fund, CancellationToken ct)
    {
        var start = VnTime.StartOfDayUtc(from);
        var end = VnTime.StartOfDayUtc(to.AddDays(1));
        var posted = db.Set<CashEntry>().AsNoTracking().Where(e => e.Status == DocumentStatus.Posted);

        var totals = await posted.Where(e => e.At < end)
            .GroupBy(e => e.Fund)
            .Select(g => new
            {
                Fund = g.Key,
                Opening = g.Where(e => e.At < start).Sum(e => e.Direction == CashDirection.In ? e.Amount : -e.Amount),
                In = g.Where(e => e.At >= start && e.Direction == CashDirection.In).Sum(e => e.Amount),
                Out = g.Where(e => e.At >= start && e.Direction == CashDirection.Out).Sum(e => e.Amount),
            })
            .ToListAsync(ct);
        var funds = Enum.GetValues<CashFund>().Select(f => totals.FirstOrDefault(t => t.Fund == f) is { } t
            ? new FundSummaryDto { Fund = f, Opening = t.Opening, In = t.In, Out = t.Out }
            : new FundSummaryDto { Fund = f, Opening = 0, In = 0, Out = 0 }).ToList();

        var entries = db.Set<CashEntry>().AsNoTracking().Where(e => e.At >= start && e.At < end);
        if (fund != null) entries = entries.Where(e => e.Fund == fund);
        var list = await entries.OrderByDescending(e => e.At).Take(Limits.MaxListSize)
            .Select(e => new CashEntryDto
            {
                Id = e.Id, Code = e.Code, At = e.At, Fund = e.Fund, Direction = e.Direction, Category = e.Category, Amount = e.Amount,
                PartnerName = e.PartnerName, RefType = e.RefType, RefId = e.RefId, RefCode = e.RefCode, Note = e.Note,
                CreatedByName = e.CreatedByName, Status = e.Status, CancelReason = e.CancelReason,
            })
            .ToListAsync(ct);
        return new CashbookDto(funds, list);
    }
}
