using Cenvo.Modules.Catalog.Domain;
using Cenvo.Modules.CarWash.Domain;

namespace Cenvo.Modules.Equipment.Persistence;

public class EquipmentModel : IModuleModel
{
    public void Build(ModelBuilder mb)
    {
        mb.Entity<Asset>(e =>
        {
            e.HasIndex(x => new { x.BranchId, x.Code }).IsUnique();
            e.HasIndex(x => new { x.BranchId, x.Status });
            e.Property(x => x.Code).HasMaxLength(30);
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Category).HasMaxLength(100);
            e.Property(x => x.SerialNumber).HasMaxLength(100);
            e.Property(x => x.Supplier).HasMaxLength(200);
            e.Property(x => x.RetireReason).HasMaxLength(500);
            e.Property(x => x.Note).HasMaxLength(1000);
            e.Ignore(x => x.IsRetired);
            e.HasMany(x => x.Usages).WithOne().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Cascade);
        });
        mb.Entity<AssetServiceUsage>(e =>
        {
            e.HasIndex(x => new { x.AssetId, x.OfferingId }).IsUnique();
            e.HasIndex(x => x.OfferingId); // wash completed → machines it runs
            e.HasOne<WashOffering>().WithMany().HasForeignKey(x => x.OfferingId).OnDelete(DeleteBehavior.Restrict);
        });
        mb.Entity<AssetRunEntry>(e =>
        {
            e.HasIndex(x => new { x.BranchId, x.AssetId, x.At });
            e.HasIndex(x => x.RefId).HasFilter("ref_id IS NOT NULL"); // cancelled wash → its entries
            e.Property(x => x.RefCode).HasMaxLength(30);
            e.Property(x => x.Note).HasMaxLength(AssetRunEntry.MaxNoteLength);
            e.HasOne<Asset>().WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Restrict);
        });
        mb.Entity<MaintenancePlan>(e =>
        {
            e.HasIndex(x => new { x.BranchId, x.AssetId });
            e.Property(x => x.Name).HasMaxLength(200);
            e.Ignore(x => x.BaselineOn);
            e.Ignore(x => x.BaselineRunMinutes);
            e.HasOne<Asset>().WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Restrict);
        });
        BuildWorks(mb);
    }

    private static void BuildWorks(ModelBuilder mb)
    {
        mb.Entity<AssetWork>(e =>
        {
            e.HasIndex(x => new { x.BranchId, x.Code }).IsUnique();
            e.HasIndex(x => new { x.BranchId, x.Status });
            e.HasIndex(x => new { x.BranchId, x.ReportedAt });
            e.HasIndex(x => new { x.BranchId, x.AssetId, x.ReportedAt });
            e.HasIndex(x => x.PlanId).HasFilter("plan_id IS NOT NULL");
            e.Property(x => x.Code).HasMaxLength(30);
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.ReportedByName).HasMaxLength(200);
            e.Property(x => x.AssigneeName).HasMaxLength(200);
            e.Property(x => x.Note).HasMaxLength(2000);
            e.Property(x => x.CancelReason).HasMaxLength(500);
            e.Property(x => x.CancelledByName).HasMaxLength(200);
            e.Ignore(x => x.IsOpen);
            e.HasOne<Asset>().WithMany().HasForeignKey(x => x.AssetId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<MaintenancePlan>().WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Parts).WithOne().HasForeignKey(x => x.WorkId).OnDelete(DeleteBehavior.Cascade);
        });
        mb.Entity<AssetWorkPart>(e =>
        {
            e.Property(x => x.ProductName).HasMaxLength(200);
            e.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
