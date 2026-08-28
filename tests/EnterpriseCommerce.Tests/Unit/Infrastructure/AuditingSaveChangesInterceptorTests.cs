using EnterpriseCommerce.Domain.Entities;
using EnterpriseCommerce.Domain.Enums;
using EnterpriseCommerce.Infrastructure.Data;
using EnterpriseCommerce.Infrastructure.Data.Interceptors;
using EnterpriseCommerce.Tests.Unit.Application;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseCommerce.Tests.Unit.Infrastructure;

public class AuditingSaveChangesInterceptorTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _db;
    private readonly FakeCurrentUserService _currentUser;

    public AuditingSaveChangesInterceptorTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _currentUser = new FakeCurrentUserService
        {
            UserId = Guid.NewGuid(),
            Email = "admin@enterprisecommerce.dev",
            IpAddress = "203.0.113.5"
        };

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection, sqlite => sqlite.MaxBatchSize(1))
            .AddInterceptors(new AuditingSaveChangesInterceptor(_currentUser))
            .Options;

        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();

        // AuditLog.UserId has a real FK to AspNetUsers, enforced by SQLite (unlike EF Core's own
        // InMemory provider) — the interceptor stamps every row with the current user's id, so that
        // id needs a matching row to satisfy it, same as Cart/Order tests need AddTestUser.
        TestDbContextFactory.AddTestUser(_db, _currentUser.UserId!.Value);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private async Task<Product> CreateProductAsync()
    {
        var category = new Category { Name = "Electronics", Slug = "electronics" };
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();

        var product = new Product
        {
            Name = "Wireless Mouse", Description = "d", Sku = "SKU-1", Price = 9.99m,
            CategoryId = category.Id, Status = ProductStatus.Active
        };
        _db.Products.Add(product);
        await _db.SaveChangesAsync();
        return product;
    }

    [Fact]
    public async Task SaveChanges_NewProduct_WritesCreatedAuditLogWithCurrentUserAndNewValues()
    {
        var product = await CreateProductAsync();

        var log = await _db.AuditLogs.SingleAsync(a => a.EntityName == nameof(Product));

        Assert.Equal("Created", log.Action);
        Assert.Equal(product.Id.ToString(), log.EntityId);
        Assert.Equal(_currentUser.UserId, log.UserId);
        Assert.Equal(_currentUser.Email, log.UserName);
        Assert.Equal(_currentUser.IpAddress, log.IpAddress);
        Assert.Null(log.OldValues);
        Assert.Contains("\"Sku\":\"SKU-1\"", log.NewValues);
    }

    [Fact]
    public async Task SaveChanges_UpdatedProduct_WritesUpdatedAuditLogWithOnlyChangedProperties()
    {
        var product = await CreateProductAsync();

        product.Price = 19.99m;
        await _db.SaveChangesAsync();

        var log = await _db.AuditLogs
            .Where(a => a.EntityName == nameof(Product) && a.Action == "Updated")
            .SingleAsync();

        Assert.Contains("\"Price\":9.99", log.OldValues);
        Assert.Contains("\"Price\":19.99", log.NewValues);
        // Name wasn't touched, so it shouldn't appear in the diff at all.
        Assert.DoesNotContain("Name", log.OldValues);
    }

    [Fact]
    public async Task SaveChanges_DeletedWarehouse_WritesDeletedAuditLogWithOldValues()
    {
        var warehouse = new Warehouse { Name = "Main", Code = "MAIN" };
        _db.Warehouses.Add(warehouse);
        await _db.SaveChangesAsync();

        _db.Warehouses.Remove(warehouse);
        await _db.SaveChangesAsync();

        var log = await _db.AuditLogs
            .Where(a => a.EntityName == nameof(Warehouse) && a.Action == "Deleted")
            .SingleAsync();

        Assert.Equal(warehouse.Id.ToString(), log.EntityId);
        Assert.Null(log.NewValues);
        Assert.Contains("\"Code\":\"MAIN\"", log.OldValues);
    }

    [Fact]
    public async Task SaveChanges_InventoryItemChange_WritesNoAuditLog()
    {
        var product = await CreateProductAsync();
        var warehouse = new Warehouse { Name = "Main", Code = "MAIN" };
        _db.Warehouses.Add(warehouse);
        await _db.SaveChangesAsync();

        _db.InventoryItems.Add(new InventoryItem { ProductId = product.Id, WarehouseId = warehouse.Id });
        await _db.SaveChangesAsync();

        // InventoryItem is deliberately excluded — its own InventoryMovement trail already covers this.
        Assert.False(await _db.AuditLogs.AnyAsync(a => a.EntityName == nameof(InventoryItem)));
    }
}
