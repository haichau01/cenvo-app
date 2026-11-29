namespace Cenvo.Modules.Payroll.Persistence;

public class PayrollModel : IModuleModel
{
    public void Build(ModelBuilder mb)
    {
        mb.Entity<MonthlyPayroll>(e =>
        {
            // One locked payroll per month; a cancelled lock leaves its row and the month can be locked again.
            e.HasIndex(x => x.Month).IsUnique().HasFilter($"status = {(int)PayrollStatus.Locked}");
            e.Property(x => x.LockedByName).HasMaxLength(100);
            e.Property(x => x.CancelledByName).HasMaxLength(100);
            e.Property(x => x.CancelReason).HasMaxLength(300);
            e.HasMany(x => x.Payslips).WithOne().HasForeignKey(x => x.PayrollId).OnDelete(DeleteBehavior.Cascade);
        });
        mb.Entity<Payslip>(e =>
        {
            e.HasIndex(x => new { x.PayrollId, x.EmployeeId }).IsUnique();
            e.HasIndex(x => x.EmployeeId); // "my payslips"
            e.Property(x => x.EmployeeName).HasMaxLength(100);
            e.Property(x => x.Position).HasMaxLength(100);
            e.Property(x => x.PaidByName).HasMaxLength(100);
            e.Ignore(x => x.IsPaid);
            e.Ignore(x => x.IsEmpty);
            e.HasMany(x => x.Entries).WithOne().HasForeignKey(x => x.PayslipId).OnDelete(DeleteBehavior.Cascade);
        });
        mb.Entity<PayslipEntry>(e =>
        {
            e.Property(x => x.Description).HasMaxLength(300);
            e.Property(x => x.RecordedByName).HasMaxLength(100);
        });
    }
}
