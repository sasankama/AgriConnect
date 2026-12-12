using Microsoft.EntityFrameworkCore;
using AgriConnect.Supplier.API.Models;

namespace AgriConnect.Supplier.API.Data
{
    public class SupplierDbContext : DbContext
    {
        public SupplierDbContext(DbContextOptions<SupplierDbContext> options)
            : base(options)
        {
        }

        public DbSet<SupplierInventory> SupplierInventories { get; set; }
        public DbSet<SupplierQuotation> SupplierQuotations { get; set; }
        public DbSet<DeliveryStatus> DeliveryStatuses { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<SupplierInventory>()
                .Property(x => x.UnitPrice)
                .HasPrecision(18, 2);

            modelBuilder.Entity<SupplierInventory>()
                .Property(x => x.AvailableQuantity)
                .HasPrecision(18, 2);

            modelBuilder.Entity<SupplierQuotation>()
                .Property(x => x.UnitPrice)
                .HasPrecision(18, 2);

            modelBuilder.Entity<SupplierQuotation>()
                .Property(x => x.Quantity)
                .HasPrecision(18, 2);
        }
    }
}