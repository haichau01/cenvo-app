using System.ComponentModel.DataAnnotations;

namespace Cenvo.Modules.Payroll.Domain;

/// <summary>
/// The locked payroll of one calendar month for the whole chain: a snapshot of every payslip. Months are locked in
/// order; a lock can be cancelled (with a reason) only for the latest month and only before anyone is paid.
/// Money record → never deleted.
/// </summary>
public class MonthlyPayroll : BaseEntity
{
    /// <summary>First day of the month.</summary>
    public DateOnly Month { get; set; }
    public PayrollStatus Status { get; set; } = PayrollStatus.Locked;
    public DateTime LockedAt { get; set; }
    public string LockedByName { get; set; } = "";
    public decimal TotalNet { get; set; }
    public int PaidCount { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancelledByName { get; set; }
    public string? CancelReason { get; set; }
    [Timestamp] public uint Version { get; set; }
    public List<Payslip> Payslips { get; set; } = [];

    /// <param name="latestLocked">Month of the latest locked payroll, if any.</param>
    /// <returns>Why the month cannot be locked; null = it can.</returns>
    public static string? LockBlocker(DateOnly month, DateOnly? latestLocked, DateOnly today)
    {
        var first = PayPeriod.FirstDay(month);
        if (latestLocked == first) return PayrollErrors.AlreadyLocked;
        if (latestLocked > first) return PayrollErrors.LaterMonthLocked;
        if (first.AddMonths(1) > today) return PayrollErrors.MonthNotOver;
        if (latestLocked is { } latest && latest.AddMonths(1) != first) return PayrollErrors.PreviousNotLocked(latest.AddMonths(1));
        return null;
    }

    public static void EnsureCanLock(DateOnly month, DateOnly? latestLocked, DateOnly today)
    {
        if (LockBlocker(month, latestLocked, today) is { } blocker) throw new BusinessException(blocker);
    }

    public static MonthlyPayroll Lock(DateOnly month, DateOnly? latestLocked, IReadOnlyCollection<Payslip> payslips, string byName,
        DateTime now, DateOnly today)
    {
        EnsureCanLock(month, latestLocked, today);
        if (payslips.Count == 0) throw new BusinessException(PayrollErrors.NothingToPay);
        var payroll = new MonthlyPayroll
        {
            Month = PayPeriod.FirstDay(month), LockedAt = now, LockedByName = byName, TotalNet = payslips.Sum(p => p.NetPay),
        };
        foreach (var slip in payslips)
        {
            slip.PayrollId = payroll.Id;
            payroll.Payslips.Add(slip);
        }
        return payroll;
    }

    /// <param name="isLatest">No later month has been locked since.</param>
    public void Cancel(string? reason, bool isLatest, string byName, DateTime now)
    {
        EnsureLocked();
        if (string.IsNullOrWhiteSpace(reason)) throw new BusinessException(PayrollErrors.ReasonRequired);
        if (PaidCount > 0) throw new BusinessException(PayrollErrors.HasPaid);
        if (!isLatest) throw new BusinessException(PayrollErrors.NotLatest);
        Status = PayrollStatus.Cancelled;
        CancelledAt = now;
        CancelledByName = byName;
        CancelReason = reason.Trim();
    }

    public void Pay(Guid payslipId, string byName, DateTime now)
    {
        EnsureLocked();
        var slip = Payslips.FirstOrDefault(p => p.Id == payslipId) ?? throw new NotFoundException("phiếu lương", payslipId);
        slip.MarkPaid(byName, now);
        PaidCount++; // also bumps Version, so a concurrent cancel fails
    }

    /// <returns>How many payslips were marked paid now.</returns>
    public int PayAll(string byName, DateTime now)
    {
        EnsureLocked();
        var unpaid = Payslips.Where(p => !p.IsPaid).ToList();
        foreach (var slip in unpaid) slip.MarkPaid(byName, now);
        PaidCount += unpaid.Count;
        return unpaid.Count;
    }

    private void EnsureLocked()
    {
        if (Status != PayrollStatus.Locked) throw new BusinessException(PayrollErrors.NotLocked);
    }
}
