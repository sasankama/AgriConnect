
using Microsoft.EntityFrameworkCore;
using AgriConnect.Admin.API.Models;

namespace AgriConnect.Admin.API.Data
{
    public class AdminDbContext : DbContext
    {
        public AdminDbContext(DbContextOptions<AdminDbContext> options)
            : base(options)
        {
        }

        public DbSet<DecisionChangeRequest> DecisionChangeRequests { get; set; }
    }
}
