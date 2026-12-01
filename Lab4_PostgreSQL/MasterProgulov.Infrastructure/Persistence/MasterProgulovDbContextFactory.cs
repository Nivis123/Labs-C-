using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MasterProgulov.Infrastructure.Persistence;


public sealed class MasterProgulovDbContextFactory : IDesignTimeDbContextFactory<MasterProgulovDbContext>
{
    public MasterProgulovDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=master_progulov;Username=postgres;Password=postgres_password";

        var optionsBuilder = new DbContextOptionsBuilder<MasterProgulovDbContext>();
        optionsBuilder.UseNpgsql(
            connectionString,
            npgsql => npgsql.MigrationsAssembly(typeof(MasterProgulovDbContext).Assembly.FullName));

        return new MasterProgulovDbContext(optionsBuilder.Options);
    }
}
