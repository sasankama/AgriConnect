using Microsoft.EntityFrameworkCore;

namespace AgriConnect.Officer.API.Data
{
    public class OfficerDbContext : DbContext
    {
        public OfficerDbContext(DbContextOptions<OfficerDbContext> options)
            : base(options)
        {
        }
    }
}