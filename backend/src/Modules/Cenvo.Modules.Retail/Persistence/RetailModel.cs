using Cenvo.Modules.Catalog.Domain;

namespace Cenvo.Modules.Retail.Persistence;

public class RetailModel : IModuleModel
{
    public void Build(ModelBuilder mb)
    {
        mb.Entity<CustomerGroup>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Note).HasMaxLength(500);
            e.HasMany(x => x.Prices).WithOne().HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Cascade);
        });
        mb.Entity<GroupPrice>(e =>
        {
            e.HasIndex(x => new { x.GroupId, x.ProductId }).IsUnique();
            e.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });
        mb.Entity<RetailCustomer>(e =>
        {
            e.HasIndex(x => x.Phone).IsUnique().HasFilter("is_deleted = false");
            e.Property(x => x.Phone).HasMaxLength(20);
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Address).HasMaxLength(500);
            e.Property(x => x.TaxCode).HasMaxLength(20);
            e.Property(x => x.Note).HasMaxLength(1000);
            e.HasOne<CustomerGroup>().WithMany().HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Restrict);
        });
        BuildInvoices(mb);
        BuildCash(mb);
        mb.Entity<WarrantyClaim>(e =>
        {
            e.HasIndex(x => new { x.BranchId, x.Code }).IsUnique();
            e.HasIndex(x => new { x.BranchId, x.Status, x.ReceivedAt });
            e.HasIndex(x => x.InvoiceLineId);
            e.Property(x => x.Code).HasMaxLength(30);
            e.Property(x => x.InvoiceCode).HasMaxLength(30);
            e.Property(x => x.ProductName).HasMaxLength(200);
            e.Property(x => x.SerialNo).HasMaxLength(100);
            e.Property(x => x.CustomerName).HasMaxLength(200);
            e.Property(x => x.CustomerPhone).HasMaxLength(20);
            e.Property(x => x.Problem).HasMaxLength(2000);
            e.Property(x => x.Resolution).HasMaxLength(2000);
            e.Property(x => x.CancelReason).HasMaxLength(500);
            e.Property(x => x.ReceivedByName).HasMaxLength(200);
            e.HasOne<RetailInvoice>().WithMany().HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void BuildInvoices(ModelBuilder mb)
    {
        mb.Entity<RetailInvoice>(e =>
        {
            e.HasIndex(x => new { x.BranchId, x.Code }).IsUnique();
            e.HasIndex(x => new { x.BranchId, x.IssuedAt });
            e.HasIndex(x => new { x.BranchId, x.CustomerId, x.Status });
            e.Property(x => x.Code).HasMaxLength(30);
            e.Property(x => x.CustomerName).HasMaxLength(200);
            e.Property(x => x.CustomerPhone).HasMaxLength(20);
            e.Property(x => x.GroupName).HasMaxLength(100);
            e.Property(x => x.SellerName).HasMaxLength(200);
            e.Property(x => x.ApprovedByName).HasMaxLength(200);
            e.Property(x => x.Note).HasMaxLength(1000);
            e.Property(x => x.CancelReason).HasMaxLength(500);
            e.Ignore(x => x.Due);
            e.Ignore(x => x.FullyReturned);
            e.HasOne<RetailCustomer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Cascade);
        });
        mb.Entity<RetailInvoiceLine>(e =>
        {
            e.Property(x => x.ProductCode).HasMaxLength(50);
            e.Property(x => x.ProductName).HasMaxLength(200);
            e.Property(x => x.UnitName).HasMaxLength(50);
            e.Ignore(x => x.RemainingQuantity);
            e.Ignore(x => x.PriceChanged);
            e.HasIndex(x => x.Serials).HasMethod("gin"); // warranty lookup by serial
            e.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });
        mb.Entity<SalesReturn>(e =>
        {
            e.HasIndex(x => new { x.BranchId, x.Code }).IsUnique();
            e.HasIndex(x => new { x.BranchId, x.At });
            e.HasIndex(x => x.InvoiceId);
            e.Property(x => x.Code).HasMaxLength(30);
            e.Property(x => x.InvoiceCode).HasMaxLength(30);
            e.Property(x => x.Reason).HasMaxLength(500);
            e.Property(x => x.CreatedByName).HasMaxLength(200);
            e.Property(x => x.CancelReason).HasMaxLength(500);
            e.HasOne<RetailInvoice>().WithMany().HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.ReturnId).OnDelete(DeleteBehavior.Cascade);
        });
        mb.Entity<SalesReturnLine>(e => e.Property(x => x.ProductName).HasMaxLength(200));
    }

    private static void BuildCash(ModelBuilder mb)
    {
        mb.Entity<CashEntry>(e =>
        {
            e.HasIndex(x => new { x.BranchId, x.Code }).IsUnique();
            e.HasIndex(x => new { x.BranchId, x.Fund, x.At });
            e.HasIndex(x => new { x.BranchId, x.SupplierId }).HasFilter("supplier_id IS NOT NULL");
            e.HasIndex(x => new { x.RefType, x.RefId }).HasFilter("ref_id IS NOT NULL");
            e.Property(x => x.Code).HasMaxLength(30);
            e.Property(x => x.PartnerName).HasMaxLength(200);
            e.Property(x => x.RefType).HasMaxLength(30);
            e.Property(x => x.RefCode).HasMaxLength(30);
            e.Property(x => x.Note).HasMaxLength(1000);
            e.Property(x => x.CreatedByName).HasMaxLength(200);
            e.Property(x => x.CancelReason).HasMaxLength(500);
            e.Ignore(x => x.Signed);
            e.Ignore(x => x.IsFromDocument);
            e.HasMany(x => x.Allocations).WithOne().HasForeignKey(x => x.EntryId).OnDelete(DeleteBehavior.Cascade);
        });
        mb.Entity<CashAllocation>(e =>
        {
            e.HasIndex(x => x.InvoiceId);
            e.HasOne<RetailInvoice>().WithMany().HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
