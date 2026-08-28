using EnterpriseCommerce.Infrastructure.Authentication;
using EnterpriseCommerce.Infrastructure.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseCommerce.Tests.Unit.Application;

internal static class TestDbContextFactory
{
    /// <summary>
    /// SQLite's in-memory mode — not EF Core's own InMemory provider — because it's a real relational
    /// database and correctly supports things this project actually relies on that InMemory doesn't:
    /// EF Core Complex Types (Order.ShippingAddress fails to even materialize under InMemory),
    /// real transactions (OrderService.CreateOrderAsync), and constraint enforcement. A fresh
    /// connection per call keeps each test's database isolated; the connection must stay open for the
    /// context's lifetime, or SQLite drops the in-memory database.
    /// </summary>
    public static AppDbContext Create()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            // MaxBatchSize(1): SQLite's EF Core provider misreports per-statement affected-row counts
            // when multiple UPDATEs are batched into one round trip, which surfaces as a spurious
            // DbUpdateConcurrencyException ("expected 1 row, got 0") on saves that touch more than one
            // entity (e.g. OrderService.ShipOrderAsync updating both the Order and an InventoryItem).
            // One statement per round trip sidesteps it; this only affects the test provider.
            .UseSqlite(connection, sqlite => sqlite.MaxBatchSize(1))
            .Options;

        var context = new AppDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }

    /// <summary>
    /// Cart/Order/RefreshToken all have a real FK from UserId to AspNetUsers — SQLite enforces it
    /// (unlike EF Core's InMemory provider, which silently let tests skip this). Domain/Application
    /// never reference ApplicationUser directly (see IApplicationDbContext), so tests reach it through
    /// AppDbContext's inherited IdentityDbContext.Users set instead.
    /// </summary>
    public static void AddTestUser(AppDbContext db, Guid userId)
    {
        db.Users.Add(new ApplicationUser
        {
            Id = userId,
            UserName = $"user-{userId:N}",
            NormalizedUserName = $"USER-{userId:N}".ToUpperInvariant(),
            Email = $"{userId:N}@test.dev",
            NormalizedEmail = $"{userId:N}@TEST.DEV".ToUpperInvariant()
        });
        db.SaveChanges();
    }
}
