namespace Cenvo.Modules.Reports.Application.Profit;

/// <summary>Profit and loss of one branch (or the chain) over one month (or the whole period).</summary>
/// <param name="Payroll">Locked payroll share, commission excluded (already in the wash gross profit).</param>
public record ProfitLine(SalesFigures Sales, decimal Payroll, decimal EquipmentWork, decimal Depreciation, decimal StockLoss,
    decimal OtherExpense, decimal OtherIncome)
{
    public static readonly ProfitLine Zero = new(SalesFigures.Zero, 0, 0, 0, 0, 0, 0);

    public decimal Expenses => Payroll + EquipmentWork + Depreciation + StockLoss + OtherExpense;
    public decimal NetProfit => Sales.GrossProfit - Expenses + OtherIncome;

    public static ProfitLine operator +(ProfitLine a, ProfitLine b) => new(a.Sales + b.Sales, a.Payroll + b.Payroll,
        a.EquipmentWork + b.EquipmentWork, a.Depreciation + b.Depreciation, a.StockLoss + b.StockLoss,
        a.OtherExpense + b.OtherExpense, a.OtherIncome + b.OtherIncome);

    public static ProfitLine Sum(IEnumerable<ProfitLine> lines) => lines.Aggregate(Zero, (total, x) => total + x);
}

public record ProfitMonth(DateOnly Month, ProfitLine Line);

/// <param name="BranchId"><see cref="Guid.Empty"/> = payroll of staff with no branch (chain view only).</param>
public record BranchProfit(Guid BranchId, string BranchName, List<ProfitMonth> Months, ProfitLine Total);

/// <param name="PayrollLocked">False → that month has no locked payroll yet, so its net profit leaves out salaries.</param>
public record MonthInfo(DateOnly Month, bool PayrollLocked);

/// <summary>Monthly profit and loss of every visible branch, with per-month and overall chain totals.</summary>
public record ProfitReport(List<MonthInfo> Months, List<BranchProfit> Branches, List<ProfitMonth> ChainMonths, ProfitLine Total);
