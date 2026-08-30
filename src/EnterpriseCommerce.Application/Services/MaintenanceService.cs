using EnterpriseCommerce.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseCommerce.Application.Services;

public class MaintenanceService : IMaintenanceService
{
    private readonly IApplicationDbContext _db;

    public MaintenanceService(IApplicationDbContext db)
    {
        _db = db;
    }

    public Task<int> CleanupExpiredRefreshTokensAsync(TimeSpan retention, CancellationToken cancellationToken = default)
    {
        var cutoff = DateTimeOffset.UtcNow - retention;

        // A token can be revoked (rotation, logout) long before its natural expiry — checked
        // separately so a revoked-but-not-yet-expired token doesn't linger until ExpiresAt anyway.
        // ExecuteDeleteAsync issues a single DELETE ... WHERE statement — no rows are loaded into
        // memory just to remove them.
        return _db.RefreshTokens
            .Where(rt => rt.ExpiresAt < cutoff || (rt.RevokedAt != null && rt.RevokedAt < cutoff))
            .ExecuteDeleteAsync(cancellationToken);
    }
}
