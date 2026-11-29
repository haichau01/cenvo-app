namespace Cenvo.Modules.Schedule.Persistence;

public class ScheduleModel : IModuleModel
{
    public void Build(ModelBuilder mb)
    {
        mb.Entity<ShiftTemplate>(e =>
        {
            e.HasIndex(x => new { x.BranchId, x.SortOrder });
            e.Property(x => x.Name).HasMaxLength(50);
            e.HasMany(x => x.Requirements).WithOne().HasForeignKey(x => x.ShiftTemplateId).OnDelete(DeleteBehavior.Cascade);
        });
        mb.Entity<ShiftRequirement>().HasKey(x => new { x.ShiftTemplateId, x.Department });
        mb.Entity<ShiftAssignment>(e =>
        {
            e.HasIndex(x => new { x.BranchId, x.Date });
            e.HasIndex(x => new { x.EmployeeId, x.StartsAt }); // overlap and weekly hours, across branches
            e.HasIndex(x => new { x.EmployeeId, x.Date, x.ShiftTemplateId }).IsUnique();
            e.Property(x => x.EmployeeName).HasMaxLength(100);
            e.Property(x => x.ShiftName).HasMaxLength(50);
            e.Ignore(x => x.Window);
        });
        mb.Entity<ScheduleSettings>().HasIndex(x => x.BranchId).IsUnique();
        BuildRequests(mb);
    }

    private static void BuildRequests(ModelBuilder mb)
    {
        var pending = $"status = {(int)RequestStatus.Pending}";
        var open = $"status IN ({(int)RequestStatus.Pending}, {(int)RequestStatus.Approved})";
        mb.Entity<Availability>(e =>
        {
            e.HasIndex(x => new { x.EmployeeId, x.Date }).IsUnique();
            e.Property(x => x.Note).HasMaxLength(200);
        });
        mb.Entity<ShiftClaim>(e =>
        {
            e.HasIndex(x => new { x.BranchId, x.Status, x.StartsAt }); // manager inbox
            e.HasIndex(x => new { x.EmployeeId, x.StartsAt }); // own requests, across branches
            e.HasIndex(x => new { x.EmployeeId, x.Date, x.ShiftTemplateId }).IsUnique().HasFilter(pending);
            e.Property(x => x.EmployeeName).HasMaxLength(100);
            e.Property(x => x.ShiftName).HasMaxLength(50);
            e.Property(x => x.ReviewedByName).HasMaxLength(100);
            e.Property(x => x.ReviewNote).HasMaxLength(300);
        });
        mb.Entity<ShiftSwap>(e =>
        {
            e.HasIndex(x => new { x.BranchId, x.Status, x.StartsAt });
            e.HasIndex(x => new { x.FromEmployeeId, x.StartsAt });
            e.HasIndex(x => new { x.ToEmployeeId, x.StartsAt });
            // One open swap per shift (waiting for the colleague or the manager).
            e.HasIndex(x => x.AssignmentId).IsUnique()
                .HasFilter($"status IN ({(int)SwapStatus.AwaitingPeer}, {(int)SwapStatus.AwaitingManager})");
            e.Property(x => x.FromEmployeeName).HasMaxLength(100);
            e.Property(x => x.ToEmployeeName).HasMaxLength(100);
            e.Property(x => x.ShiftName).HasMaxLength(50);
            e.Property(x => x.ToShiftName).HasMaxLength(50);
            e.Property(x => x.Note).HasMaxLength(300);
            e.Property(x => x.ReviewedByName).HasMaxLength(100);
            e.Property(x => x.ReviewNote).HasMaxLength(300);
            e.Ignore(x => x.IsOpen);
        });
        mb.Entity<LeaveRequest>(e =>
        {
            e.HasIndex(x => new { x.BranchId, x.Status, x.StartsAt });
            e.HasIndex(x => new { x.EmployeeId, x.Date }); // allowance used, timesheets
            e.HasIndex(x => x.AssignmentId).IsUnique().HasFilter(open);
            e.Property(x => x.EmployeeName).HasMaxLength(100);
            e.Property(x => x.ShiftName).HasMaxLength(50);
            e.Property(x => x.Reason).HasMaxLength(300);
            e.Property(x => x.ReviewedByName).HasMaxLength(100);
            e.Property(x => x.ReviewNote).HasMaxLength(300);
        });
    }
}
