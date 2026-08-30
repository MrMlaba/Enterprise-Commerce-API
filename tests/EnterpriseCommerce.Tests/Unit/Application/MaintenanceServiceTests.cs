using EnterpriseCommerce.Application.Services;
using EnterpriseCommerce.Domain.Entities;
using EnterpriseCommerce.Infrastructure.Data;

namespace EnterpriseCommerce.Tests.Unit.Application;

public class MaintenanceServiceTests : IDisposable
{
    private readonly AppDbContext _db = TestDbContextFactory.Create();
    private readonly MaintenanceService _sut;
    private readonly Guid _userId = Guid.NewGuid();

    public MaintenanceServiceTests()
    {
        _sut = new MaintenanceService(_db);
        TestDbContextFactory.AddTestUser(_db, _userId);
    }

    public void Dispose() => _db.Dispose();

    private RefreshToken AddToken(DateTimeOffset expiresAt, DateTimeOffset? revokedAt = null)
    {
        var token = new RefreshToken
        {
            UserId = _userId,
            TokenHash = Guid.NewGuid().ToString("N"),
            ExpiresAt = expiresAt,
            RevokedAt = revokedAt
        };
        _db.RefreshTokens.Add(token);
        _db.SaveChanges();
        return token;
    }

    [Fact]
    public async Task CleanupExpiredRefreshTokensAsync_ExpiredWellPastRetention_IsDeleted()
    {
        AddToken(expiresAt: DateTimeOffset.UtcNow.AddDays(-40));

        var deletedCount = await _sut.CleanupExpiredRefreshTokensAsync(TimeSpan.FromDays(30));

        Assert.Equal(1, deletedCount);
        Assert.Empty(_db.RefreshTokens);
    }

    [Fact]
    public async Task CleanupExpiredRefreshTokensAsync_ExpiredWithinRetentionWindow_IsKept()
    {
        AddToken(expiresAt: DateTimeOffset.UtcNow.AddDays(-5));

        var deletedCount = await _sut.CleanupExpiredRefreshTokensAsync(TimeSpan.FromDays(30));

        Assert.Equal(0, deletedCount);
        Assert.Single(_db.RefreshTokens);
    }

    [Fact]
    public async Task CleanupExpiredRefreshTokensAsync_StillActiveToken_IsKept()
    {
        AddToken(expiresAt: DateTimeOffset.UtcNow.AddDays(7));

        var deletedCount = await _sut.CleanupExpiredRefreshTokensAsync(TimeSpan.FromDays(30));

        Assert.Equal(0, deletedCount);
        Assert.Single(_db.RefreshTokens);
    }

    [Fact]
    public async Task CleanupExpiredRefreshTokensAsync_RevokedLongAgoButNotYetNaturallyExpired_IsDeleted()
    {
        // Revoked (e.g. via rotation) well over a month ago, but its original ExpiresAt is still
        // in the future — revocation, not natural expiry, is what should drive cleanup here.
        AddToken(expiresAt: DateTimeOffset.UtcNow.AddDays(2), revokedAt: DateTimeOffset.UtcNow.AddDays(-40));

        var deletedCount = await _sut.CleanupExpiredRefreshTokensAsync(TimeSpan.FromDays(30));

        Assert.Equal(1, deletedCount);
        Assert.Empty(_db.RefreshTokens);
    }
}
