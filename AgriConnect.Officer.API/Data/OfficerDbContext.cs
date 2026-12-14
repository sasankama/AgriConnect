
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
    }
}
