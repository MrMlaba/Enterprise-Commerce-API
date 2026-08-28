using EnterpriseCommerce.Application.Interfaces;
using EnterpriseCommerce.Domain.Entities;
using EnterpriseCommerce.Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EnterpriseCommerce.Infrastructure.Data;

/// <summary>
/// Owns the full schema: ASP.NET Core Identity's tables (via the IdentityDbContext base) plus every
/// domain entity. A single DbContext keeps the schema and migration history coherent; Domain entities
/// stay Identity-agnostic by referencing users through a bare Guid UserId (see ApplicationUser).
/// Implements IApplicationDbContext so Application-layer services can depend on the abstraction
/// instead of this concrete, Identity-flavored class.
/// </summary>
public class AppDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>, IApplicationDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<InventoryMovement> InventoryMovements => Set<InventoryMovement>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default) =>
        Database.BeginTransactionAsync(cancellationToken);

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        if (!Database.IsNpgsql())
        {
            IgnoreXminConcurrencyTokensForNonPostgresProviders(builder);
            ConvertDateTimeOffsetsForNonPostgresProviders(builder);
        }
    }

    /// <summary>
    /// Product/InventoryItem/Order map their RowVersion property to PostgreSQL's xmin system column
    /// for optimistic concurrency (see their configurations) — a Postgres-only mechanism with no
    /// SQLite equivalent. Tests run against SQLite (see TestDbContextFactory) purely because it's a
    /// real relational database where EF Core Complex Types and transactions actually work, unlike
    /// EF Core's own InMemory provider; there, the property is unmapped entirely rather than
    /// reconfigured — it doesn't back a real column under SQLite either way, and removing it outright
    /// is what actually keeps it out of every generated INSERT/UPDATE/WHERE, including the
    /// concurrency check itself (adjusting ValueGenerated/IsConcurrencyToken in place still left SQLite
    /// generating concurrency-checked UPDATEs against a column that was never being kept in sync).
    /// </summary>
    private static void IgnoreXminConcurrencyTokensForNonPostgresProviders(ModelBuilder builder)
    {
        foreach (var entityType in builder.Model.GetEntityTypes().ToList())
        {
            if (entityType.FindProperty("RowVersion") is not null)
                builder.Entity(entityType.ClrType).Ignore("RowVersion");
        }
    }

    /// <summary>
    /// SQLite's EF Core provider refuses to translate ORDER BY on a DateTimeOffset property at all
    /// (values with different offsets don't sort correctly as plain text — a real limitation, just one
    /// Postgres's native timestamptz type doesn't share). Every timestamp in this app is created via
    /// DateTimeOffset.UtcNow, so the offset is always zero; storing as plain UTC DateTime for non-Postgres
    /// providers is a lossless round trip there and makes ordering (e.g. "most recent orders first")
    /// translatable again, without changing how Postgres stores or queries these columns.
    /// </summary>
    private static void ConvertDateTimeOffsetsForNonPostgresProviders(ModelBuilder builder)
    {
        var converter = new ValueConverter<DateTimeOffset, DateTime>(
            toProvider => toProvider.UtcDateTime,
            fromProvider => new DateTimeOffset(DateTime.SpecifyKind(fromProvider, DateTimeKind.Utc)));

        var nullableConverter = new ValueConverter<DateTimeOffset?, DateTime?>(
            toProvider => toProvider.HasValue ? toProvider.Value.UtcDateTime : null,
            fromProvider => fromProvider.HasValue ? new DateTimeOffset(DateTime.SpecifyKind(fromProvider.Value, DateTimeKind.Utc)) : null);

        foreach (var entityType in builder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(DateTimeOffset))
                    property.SetValueConverter(converter);
                else if (property.ClrType == typeof(DateTimeOffset?))
                    property.SetValueConverter(nullableConverter);
            }
        }
    }
}
