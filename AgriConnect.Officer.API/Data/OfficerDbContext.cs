
using Microsoft.EntityFrameworkCore;
using AgriConnect.Officer.API.Models;

namespace AgriConnect.Officer.API.Data
{
    public class OfficerDbContext : DbContext
    {
        public OfficerDbContext(DbContextOptions<OfficerDbContext> options)
            : base(options)
        {
        }

        public DbSet<OfficerVerification> OfficerVerifications { get; set; }

        public DbSet<OfficerDecisionHistory> OfficerDecisionHistories { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<OfficerVerification>()
                .HasIndex(verification => verification.SupplierQuotationId)
                .IsUnique()
                .HasFilter("[SupplierQuotationId] IS NOT NULL")
                .HasDatabaseName("UX_OfficerVerifications_SupplierQuotationId");

            modelBuilder.Entity<OfficerVerification>()
                .HasIndex(verification => verification.SupplyRequestId)
                .IsUnique()
                .HasFilter("[SupplierQuotationId] IS NULL")
                .HasDatabaseName("UX_OfficerVerifications_SupplyRequestId");
        }
    }
}
