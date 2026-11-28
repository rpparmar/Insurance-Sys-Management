using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace InsuranceSys.Infrastructure.Database
{
    /// <summary>
    /// Builds <see cref="EfdbContext"/> for EF Core tools without opening a tenant database.
    /// </summary>
    public sealed class EfdbContextDesignTimeFactory : IDesignTimeDbContextFactory<EfdbContext>
    {
        /// <summary>
        /// Uses the same placeholder SQL Server connection as application startup so the model compiles offline.
        /// </summary>
        public EfdbContext CreateDbContext(string[] args)
        {
            var options = new DbContextOptionsBuilder<EfdbContext>()
                .UseSqlServer("Server=placeholder;Database=placeholder;Trusted_Connection=True;")
                .Options;
            return new EfdbContext(options);
        }
    }
}
