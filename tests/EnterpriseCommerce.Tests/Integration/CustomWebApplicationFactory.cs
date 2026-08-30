using System.Net.Http.Json;
using System.Text.Json;
using EnterpriseCommerce.Infrastructure.Data;
using EnterpriseCommerce.Infrastructure.Data.Interceptors;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace EnterpriseCommerce.Tests.Integration;

/// <summary>
/// Boots the real API — the real DI container, middleware pipeline (auth, ValidationFilter,
/// DomainExceptionHandler, rate limiting), and routing — against a SQLite in-memory database instead
/// of Postgres, the same substitution TestDbContextFactory makes for Application-layer unit tests and
/// for the same reason (a real relational database, no Docker dependency). Runs under a "Testing"
/// environment name specifically so Program.cs's Development-only block (Swagger, EF migrations,
/// seeding) never executes — those migrations are Npgsql-specific SQL that would fail outright
/// against SQLite; EnsureCreated() + DbInitializer.SeedAsync(...) are called here instead, doing by
/// hand what that block does against a real Postgres database.
///
/// The two BackgroundServices are explicitly disabled: they're already covered by their own
/// Application-layer tests (Phase 12), and — more importantly — WebApplicationFactory starts the host
/// (and therefore any IHostedService) before CreateHost's post-processing below gets to run
/// EnsureCreated(), so an enabled service's immediate first pass would race the schema actually
/// existing yet.
/// </summary>
public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly Dictionary<string, string> _tokenCache = [];

    public CustomWebApplicationFactory()
    {
        _connection.Open();

        // AddInfrastructure() throws at startup if these are missing. The connection string is never
        // actually used — ConfigureWebHost below swaps AppDbContext to SQLite before anything reads
        // it — and Redis is designed to tolerate being unreachable (AbortOnConnectFail: false; see
        // RedisCacheService / README, Design Decisions), so a garbage endpoint is fine there too.
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", "Host=localhost;Database=unused;Username=unused;Password=unused");
        Environment.SetEnvironmentVariable("ConnectionStrings__Redis", "localhost:0");
        Environment.SetEnvironmentVariable("Jwt__Secret", "integration-test-signing-secret-at-least-32-bytes-long!!");
        Environment.SetEnvironmentVariable("BackgroundServices__StaleOrderCancellation__Enabled", "false");
        Environment.SetEnvironmentVariable("BackgroundServices__RefreshTokenCleanup__Enabled", "false");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // Removing only the DbContextOptions<AppDbContext> descriptor isn't enough: AddDbContext
            // is designed to let multiple calls compose their configuration together via
            // IDbContextOptionsConfiguration<AppDbContext>, so Program.cs's original UseNpgsql(...)
            // configuration action would still run alongside a newly-added UseSqlite(...) one against
            // the same builder — "only a single database provider can be registered" at that point.
            // Both descriptor types have to go before re-adding.
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();

            // Mirrors AddInfrastructure()'s own AddDbContext call exactly (interceptor included) —
            // only the provider changes.
            services.AddDbContext<AppDbContext>((sp, options) =>
                options.UseSqlite(_connection).AddInterceptors(sp.GetRequiredService<AuditingSaveChangesInterceptor>()));
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.EnsureCreated();
        DbInitializer.SeedAsync(scope.ServiceProvider).GetAwaiter().GetResult();

        return host;
    }

    /// <summary>
    /// Logs in as one of the seeded dev accounts and caches the access token for the lifetime of the
    /// factory — tests within the same collection share this factory and run sequentially, so a plain
    /// dictionary (no locking) is safe, and it keeps the "auth" endpoint's tight rate limit (10/min)
    /// from becoming a real constraint just because many tests need, say, a Manager token.
    /// </summary>
    public async Task<string> LoginAsync(string email, string password)
    {
        if (_tokenCache.TryGetValue(email, out var cached))
            return cached;

        using var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var token = body.GetProperty("accessToken").GetString()!;
        _tokenCache[email] = token;
        return token;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _connection.Dispose();
    }
}
