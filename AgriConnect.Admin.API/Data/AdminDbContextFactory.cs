
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace AgriConnect.Admin.API.Data
{
    public class AdminDbContextFactory
        : IDesignTimeDbContextFactory<AdminDbContext>
    {
        public AdminDbContext CreateDbContext(string[] args)
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json")
                .Build();

            var connectionString =
                configuration.GetConnectionString("AdminConnection");

            var optionsBuilder =
                new DbContextOptionsBuilder<AdminDbContext>();

            optionsBuilder.UseSqlServer(connectionString);

            return new AdminDbContext(optionsBuilder.Options);
        }
    }
}
