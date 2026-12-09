
using Microsoft.EntityFrameworkCore;
using AgriConnect.Farmer.API.Models;


namespace AgriConnect.Farmer.API.Data
{
    public class FarmerDbContext : DbContext
    {
        public FarmerDbContext(DbContextOptions<FarmerDbContext> options)
            : base(options)
        {
        }

        public DbSet<CropListing> CropListings { get; set; }
        public DbSet<SupplyRequest> SupplyRequests { get; set; }
        public DbSet<OrderConfirmation> OrderConfirmations { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<CropListing>()
                .Property(c => c.QuantityKg)
                .HasPrecision(18, 2);

            modelBuilder.Entity<CropListing>()
                .Property(c => c.PricePerKg)
                .HasPrecision(18, 2);

            modelBuilder.Entity<SupplyRequest>()
                .Property(s => s.Quantity)
                .HasPrecision(18, 2);
        }
    }
}
