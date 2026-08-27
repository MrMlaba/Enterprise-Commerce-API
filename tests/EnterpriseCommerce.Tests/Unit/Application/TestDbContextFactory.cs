using EnterpriseCommerce.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseCommerce.Tests.Unit.Application;

internal static class TestDbContextFactory
{
    // A fresh, uniquely-named InMemory database per call keeps tests isolated from each other.
    public static AppDbContext Create()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }
}
