namespace Cenvo.Modules.Payroll.Domain;

/// <summary>A draft is never stored (it is worked out live); locking snapshots it.</summary>
public enum PayrollStatus { Locked = 1, Cancelled = 2 }

/// <summary>
/// Lines listed on a payslip. The first three share the numbers of <see cref="AdjustmentKind"/> (they come from HR).
/// </summary>
public enum PayslipEntryKind { Advance = 1, Bonus = 2, Penalty = 3, CommissionReversal = 4 }
