using EnterpriseCommerce.Application.DTOs.Audit;
using EnterpriseCommerce.Application.Services;
using EnterpriseCommerce.Domain.Entities;
using EnterpriseCommerce.Infrastructure.Data;
using EnterpriseCommerce.Tests.Unit.Infrastructure;

namespace EnterpriseCommerce.Tests.Unit.Application;

public class AuditServiceTests : IDisposable
{
    private readonly AppDbContext _db = TestDbContextFactory.Create();
    private readonly FakeCurrentUserService _currentUser = new()
    {
        UserId = Guid.NewGuid(),
        Email = "manager@enterprisecommerce.dev",
        IpAddress = "198.51.100.7"
    };
    private readonly AuditService _sut;

    public AuditServiceTests()
    {
        // AuditLog.UserId has a real FK to AspNetUsers, enforced by SQLite — every UserId a test
        // writes (the ambient current user, or an explicit override) needs a matching row.
        TestDbContextFactory.AddTestUser(_db, _currentUser.UserId!.Value);
        _sut = new AuditService(_db, _currentUser);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task LogAsync_UsesCurrentUserByDefault()
    {
        await _sut.LogAsync("Login", "User", _currentUser.UserId!.Value.ToString());

        var log = Assert.Single(_db.AuditLogs);
        Assert.Equal(_currentUser.UserId, log.UserId);
        Assert.Equal(_currentUser.Email, log.UserName);
        Assert.Equal(_currentUser.IpAddress, log.IpAddress);
        Assert.Equal("Login", log.Action);
    }

    [Fact]
    public async Task LogAsync_ExplicitUserIdAndUserName_OverridesCurrentUser()
    {
        var newUserId = Guid.NewGuid();
        TestDbContextFactory.AddTestUser(_db, newUserId);

        await _sut.LogAsync("Register", "User", newUserId.ToString(), userId: newUserId, userName: "newcustomer@example.com");

        var log = Assert.Single(_db.AuditLogs);
        Assert.Equal(newUserId, log.UserId);
        Assert.Equal("newcustomer@example.com", log.UserName);
        // IP still comes from the ambient current-user/request context — there's no per-call override for it.
        Assert.Equal(_currentUser.IpAddress, log.IpAddress);
    }

    [Fact]
    public async Task LogAsync_SerializesOldAndNewValuesAsJson()
    {
        await _sut.LogAsync(
            "Updated", "Product", Guid.NewGuid().ToString(),
            oldValues: new { Price = 9.99m }, newValues: new { Price = 19.99m });

        var log = Assert.Single(_db.AuditLogs);
        Assert.Contains("9.99", log.OldValues);
        Assert.Contains("19.99", log.NewValues);
    }

    [Fact]
    public async Task GetPagedAsync_FiltersByEntityNameAndUserId()
    {
        var otherUserId = Guid.NewGuid();
        TestDbContextFactory.AddTestUser(_db, otherUserId);
        await _sut.LogAsync("Created", "Product", Guid.NewGuid().ToString());
        await _sut.LogAsync("Created", "Category", Guid.NewGuid().ToString());
        await _sut.LogAsync("Login", "User", otherUserId.ToString(), userId: otherUserId, userName: "other@example.com");

        var productLogs = await _sut.GetPagedAsync(new AuditLogQueryParameters { EntityName = "Product" });
        Assert.Single(productLogs.Items);
        Assert.Equal("Product", productLogs.Items[0].EntityName);

        var otherUserLogs = await _sut.GetPagedAsync(new AuditLogQueryParameters { UserId = otherUserId });
        Assert.Single(otherUserLogs.Items);
        Assert.Equal("Login", otherUserLogs.Items[0].Action);
    }

    [Fact]
    public async Task GetPagedAsync_OrdersByTimestampDescending()
    {
        // Written directly (not via LogAsync) with explicit, clearly-separated timestamps — LogAsync
        // always stamps DateTimeOffset.UtcNow, and two calls made back-to-back in the same test can
        // land within the same clock tick on Windows, making an order-by-UtcNow assertion flaky.
        var now = DateTimeOffset.UtcNow;
        _db.AuditLogs.Add(new() { Action = "First", EntityName = "Product", EntityId = "1", Timestamp = now.AddMinutes(-5) });
        _db.AuditLogs.Add(new() { Action = "Second", EntityName = "Product", EntityId = "2", Timestamp = now });
        await _db.SaveChangesAsync();

        var result = await _sut.GetPagedAsync(new AuditLogQueryParameters());

        Assert.Equal("Second", result.Items[0].Action);
        Assert.Equal("First", result.Items[1].Action);
    }
}
