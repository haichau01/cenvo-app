using Cenvo.Modules.Equipment.Domain;
using Cenvo.Modules.Inventory.Domain;
using Cenvo.Modules.Retail.Domain;

namespace Cenvo.Modules.Reports.Application.Profit;

/// <summary>Operating costs (and other income) of one branch on one Vietnam day.</summary>
public record BranchDayExpenses
{
    public required Guid BranchId { get; init; }
    public required DateOnly Date { get; init; }
    /// <summary>Finished repairs and maintenance: labour + spare parts.</summary>
    public decimal EquipmentWork { get; init; }
    /// <summary>Stock written off, used internally, and stocktake shortages (surpluses reduce it).</summary>
    public decimal StockLoss { get; init; }
    /// <summary>Manual payments in the cash book (not supplier payments: goods are counted as cost when sold).</summary>
    public decimal OtherExpense { get; init; }
    /// <summary>Manual receipts in the cash book.</summary>
    public decimal OtherIncome { get; init; }
}

/// <summary>Day-dated operating costs per branch, each grouped in SQL. Branch-filtered like their source documents.</summary>
public class ExpenseQueryService(AppDbContext db)
{
    private static readonly StockDocumentType[] LossTypes =
        [StockDocumentType.DisposalIssue, StockDocumentType.InternalIssue, StockDocumentType.Stocktake];

    public async Task<List<BranchDayExpenses>> Daily(DateOnly from, DateOnly to, CancellationToken ct)
    {
        var (fromUtc, toUtc) = ReportPeriod.Utc(from, to);
        var works = await WorkDays(from, to, ct);
        var losses = await StockLossDays(fromUtc, toUtc, ct);
        var cash = await CashDays(fromUtc, toUtc, ct);

        var rows = works.Select(w => new BranchDayExpenses { BranchId = w.BranchId, Date = w.Date, EquipmentWork = w.Amount })
            .Concat(losses.Select(l => new BranchDayExpenses { BranchId = l.BranchId, Date = DateOnly.FromDateTime(l.Day), StockLoss = l.Amount }))
            .Concat(cash.Select(c => new BranchDayExpenses
            {
                BranchId = c.BranchId, Date = DateOnly.FromDateTime(c.Day),
                OtherExpense = c.Category == CashCategory.OtherExpense ? c.Amount : 0,
                OtherIncome = c.Category == CashCategory.OtherIncome ? c.Amount : 0,
            }));

        return rows.GroupBy(r => (r.BranchId, r.Date))
            .Select(g => new BranchDayExpenses
            {
                BranchId = g.Key.BranchId, Date = g.Key.Date,
                EquipmentWork = g.Sum(r => r.EquipmentWork), StockLoss = g.Sum(r => r.StockLoss),
                OtherExpense = g.Sum(r => r.OtherExpense), OtherIncome = g.Sum(r => r.OtherIncome),
            })
            .ToList();
    }

    private record WorkRow(Guid BranchId, DateOnly Date, decimal Amount);

    private Task<List<WorkRow>> WorkDays(DateOnly from, DateOnly to, CancellationToken ct) =>
        db.Set<AssetWork>().AsNoTracking()
            .Where(w => w.Status == WorkStatus.Done && w.DoneOn >= from && w.DoneOn <= to)
            .GroupBy(w => new { w.BranchId, DoneOn = w.DoneOn!.Value })
            .Select(g => new WorkRow(g.Key.BranchId, g.Key.DoneOn, g.Sum(w => w.TotalCost)))
            .ToListAsync(ct);

    private class AmountRow
    {
        public required Guid BranchId { get; init; }
        public required DateTime Day { get; init; }
        public required decimal Amount { get; init; }
        public CashCategory Category { get; init; }
    }

    /// <summary>
    /// Value that left stock without a sale. Read from the ledger so cancelled documents (reversed on the same date) net to
    /// zero. Spare parts for equipment work are left out: they are already in the work's cost.
    /// </summary>
    private Task<List<AmountRow>> StockLossDays(DateTime fromUtc, DateTime toUtc, CancellationToken ct) =>
        (from movement in db.Set<StockMovement>().AsNoTracking()
         join doc in db.Set<StockDocument>() on movement.DocumentId equals doc.Id
         where LossTypes.Contains(movement.DocumentType) && movement.Date >= fromUtc && movement.Date < toUtc
               && (doc.RefType == null || doc.RefType != AssetWork.StockRefType)
         let day = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(movement.Date, VnTime.ZoneId).Date
         group -movement.Quantity * movement.UnitCost by new { movement.BranchId, Day = day } into g
         select new AmountRow { BranchId = g.Key.BranchId, Day = g.Key.Day, Amount = Math.Round(g.Sum(), 0) })
        .ToListAsync(ct);

    private Task<List<AmountRow>> CashDays(DateTime fromUtc, DateTime toUtc, CancellationToken ct) =>
        db.Set<CashEntry>().AsNoTracking()
            .Where(e => e.Status == DocumentStatus.Posted && e.RefType == null && e.At >= fromUtc && e.At < toUtc
                        && (e.Category == CashCategory.OtherExpense || e.Category == CashCategory.OtherIncome))
            .GroupBy(e => new { e.BranchId, Day = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(e.At, VnTime.ZoneId).Date, e.Category })
            .Select(g => new AmountRow { BranchId = g.Key.BranchId, Day = g.Key.Day, Category = g.Key.Category, Amount = g.Sum(e => e.Amount) })
            .ToListAsync(ct);
}
