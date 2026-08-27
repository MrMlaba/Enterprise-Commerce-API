using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EnterpriseCommerce.Infrastructure.Data;

/// <summary>
/// Lets `dotnet ef` commands construct AppDbContext directly at design time without spinning up the
/// full API host (DI, Identity, etc.). Not used at runtime — Program.cs wires up AppDbContext via
/// AddInfrastructure instead.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=enterprise_commerce;Username=enterprise_commerce;Password=devpassword123";

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new AppDbContext(optionsBuilder.Options);
    }
}
