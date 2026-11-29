namespace Cenvo.Modules.Hr.Application.PayInputs;

/// <summary>Pay terms and adjustments for the monthly payroll (called by the Payroll module).</summary>
public class PayInputQueryService(AppDbContext db, IUserAccounts accounts) : IPayrollInputs
{
    /// <summary>A whole chain's month fits well under this.</summary>
    public const int MaxRows = 5000;

    public async Task<List<PayProfile>> Profiles(DateOnly month, IReadOnlyCollection<Guid> alsoInclude, CancellationToken ct)
    {
        var (first, last) = PayPeriod.Of(month);
        var employees = await db.Set<Employee>().AsNoTracking()
            .Where(e => (e.HireDate <= last && (e.LeaveDate == null || e.LeaveDate >= first)) || alsoInclude.Contains(e.Id))
            .Select(e => new ProfileRow
            {
                Id = e.Id,
                Department = e.Department,
                Position = e.Position,
                Rate = e.SalaryRates.Where(r => r.EffectiveFrom <= first).OrderByDescending(r => r.EffectiveFrom)
                    .Select(r => new RateRow { MonthlySalary = r.MonthlySalary, Allowance = r.Allowance, OvertimeHourlyRate = r.OvertimeHourlyRate })
                    .FirstOrDefault(),
            })
            .Take(MaxRows)
            .ToListAsync(ct);

        var names = (await accounts.List(employees.Select(e => e.Id).ToList(), ct)).ToDictionary(u => u.Id, u => u.FullName);
        return employees.Select(e => new PayProfile
        {
            EmployeeId = e.Id,
            FullName = names.GetValueOrDefault(e.Id, ""),
            Department = e.Department,
            Position = e.Position,
            HasRate = e.Rate != null,
            MonthlySalary = e.Rate?.MonthlySalary ?? 0,
            Allowance = e.Rate?.Allowance ?? 0,
            OvertimeHourlyRate = e.Rate?.OvertimeHourlyRate ?? 0,
        }).ToList();
    }

    public Task<List<PayAdjustmentFact>> Adjustments(DateOnly month, CancellationToken ct)
    {
        var (first, last) = PayPeriod.Of(month);
        return db.Set<PayAdjustment>().AsNoTracking()
            .Where(a => a.Status == AdjustmentStatus.Active && a.Date >= first && a.Date <= last)
            .OrderBy(a => a.Date).ThenBy(a => a.CreatedAt)
            .Take(MaxRows)
            .Select(a => new PayAdjustmentFact
            {
                Id = a.Id,
                EmployeeId = a.EmployeeId,
                Kind = a.Kind,
                Amount = a.Amount,
                Date = a.Date,
                Reason = a.Reason,
                RecordedByName = a.RecordedByName,
            })
            .ToListAsync(ct);
    }

    private record ProfileRow
    {
        public required Guid Id { get; init; }
        public required Department Department { get; init; }
        public required string Position { get; init; }
        public RateRow? Rate { get; init; }
    }

    private record RateRow
    {
        public required decimal MonthlySalary { get; init; }
        public required decimal Allowance { get; init; }
        public required decimal OvertimeHourlyRate { get; init; }
    }
}
