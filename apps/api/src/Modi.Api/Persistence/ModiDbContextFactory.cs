using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Modi.Api.Persistence;

public sealed class ModiDbContextFactory : IDesignTimeDbContextFactory<ModiDbContext>
{
    public ModiDbContext CreateDbContext(string[] args)
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";

        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile($"appsettings.{environment}.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("ConnectionStrings:Postgres is required for design-time services.");

        var optionsBuilder = new DbContextOptionsBuilder<ModiDbContext>();
        optionsBuilder.UseNpgsql(connectionString);
        return new ModiDbContext(optionsBuilder.Options);
    }
}
