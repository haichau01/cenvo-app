using Cenvo.Modules.Catalog.Domain;

namespace Cenvo.Modules.Storefront.Persistence;

public class StorefrontModel : IModuleModel
{
    public void Build(ModelBuilder mb)
    {
        mb.Entity<OnlineOrder>(e =>
        {
            e.HasIndex(x => new { x.BranchId, x.Code }).IsUnique();
            e.HasIndex(x => new { x.BranchId, x.ClientRequestId }).IsUnique();
            e.HasIndex(x => x.TrackingToken).IsUnique();
            // Cashier inbox: open orders and today's, newest first; open orders per phone.
            e.HasIndex(x => new { x.BranchId, x.Status, x.PlacedAt });
            e.HasIndex(x => new { x.BranchId, x.CustomerPhone, x.Status });
            // Requests waiting per table (limit, and turning them down when the table's QR changes).
            e.HasIndex(x => new { x.BranchId, x.TableId, x.Status });
            e.Property(x => x.TableName).HasMaxLength(100);
            e.Property(x => x.Code).HasMaxLength(30);
            e.Property(x => x.TrackingToken).HasMaxLength(32);
            e.Property(x => x.CustomerName).HasMaxLength(OnlineOrder.MaxNameLength);
            e.Property(x => x.CustomerPhone).HasMaxLength(20);
            e.Property(x => x.Note).HasMaxLength(OnlineOrder.MaxNoteLength);
            e.Property(x => x.RejectReason).HasMaxLength(OnlineOrder.MaxNoteLength);
            e.Property(x => x.CafeOrderCode).HasMaxLength(30);
            e.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
        });
        mb.Entity<OnlineOrderLine>(e =>
        {
            e.Ignore(x => x.Amount);
            e.Property(x => x.Note).HasMaxLength(OnlineOrder.MaxNoteLength);
            e.HasMany(x => x.Toppings).WithOne().HasForeignKey(x => x.LineId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });
        mb.Entity<OnlineOrderTopping>()
            .HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}
