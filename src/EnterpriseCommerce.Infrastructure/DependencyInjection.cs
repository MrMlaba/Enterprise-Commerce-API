using EnterpriseCommerce.Application.Interfaces;
using EnterpriseCommerce.Infrastructure.Authentication;
using EnterpriseCommerce.Infrastructure.BackgroundServices;
using EnterpriseCommerce.Infrastructure.Caching;
using EnterpriseCommerce.Infrastructure.Data;
using EnterpriseCommerce.Infrastructure.Data.Interceptors;
using EnterpriseCommerce.Infrastructure.ExternalServices;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace EnterpriseCommerce.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is not configured. Set it via appsettings, " +
                "or the ConnectionStrings__DefaultConnection environment variable.");

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();

        // Scoped (not the AddDbContext<T>(Action<DbContextOptionsBuilder>) overload) so the
        // interceptor can be resolved from the same scope's ICurrentUserService — the DbContext
        // options factory below receives that scope's IServiceProvider precisely to make this work.
        services.AddScoped<AuditingSaveChangesInterceptor>();
        services.AddDbContext<AppDbContext>((sp, options) =>
            options.UseNpgsql(connectionString).AddInterceptors(sp.GetRequiredService<AuditingSaveChangesInterceptor>()));
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireDigit = true;
                options.User.RequireUniqueEmail = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));

        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IAuthService, AuthService>();

        var redisConnectionString = configuration.GetConnectionString("Redis")
            ?? throw new InvalidOperationException(
                "Connection string 'Redis' is not configured. Set it via appsettings, " +
                "or the ConnectionStrings__Redis environment variable.");

        services.AddSingleton<IConnectionMultiplexer>(_ =>
        {
            var options = ConfigurationOptions.Parse(redisConnectionString);
            // Caching is a performance optimization, not a hard dependency: the API must still start
            // (and keep running) even if Redis is unreachable — see RedisCacheService for the other
            // half of this, which treats every Redis failure as a cache miss rather than an error.
            // Short timeouts matter here too: StackExchange.Redis's 5s default SyncTimeout would mean
            // every request pays a 5-second penalty while Redis is down, which defeats the point of
            // "degrade gracefully" — a request should fail over to Postgres in ~1s, not stall for 5.
            options.AbortOnConnectFail = false;
            options.ConnectTimeout = 500;
            options.SyncTimeout = 300;
            options.AsyncTimeout = 300;
            options.ConnectRetry = 1;
            options.KeepAlive = 30;
            return ConnectionMultiplexer.Connect(options);
        });
        services.AddScoped<ICacheService, RedisCacheService>();

        // Swap for a real provider (e.g. StripePaymentGateway) here when one exists — nothing else changes.
        services.AddScoped<IPaymentGateway, FakePaymentGateway>();

        services.Configure<StaleOrderCancellationOptions>(configuration.GetSection(StaleOrderCancellationOptions.SectionName));
        services.AddHostedService<StaleOrderCancellationService>();

        services.Configure<RefreshTokenCleanupOptions>(configuration.GetSection(RefreshTokenCleanupOptions.SectionName));
        services.AddHostedService<RefreshTokenCleanupService>();

        return services;
    }
}
