namespace EnterpriseCommerce.Application.Interfaces;

/// <summary>
/// Periodic hygiene tasks that don't belong to any single domain module — driven by the background
/// services in Infrastructure, but implemented here (against IApplicationDbContext only, no Identity
/// coupling) so the actual cleanup logic stays unit-testable like any other Application service.
/// </summary>
public interface IMaintenanceService
{
    /// <summary>
    /// Deletes refresh tokens that have been expired or revoked for longer than <paramref name="retention"/>
    /// — every login/refresh leaves a row behind, so without this the table grows without bound. Returns
    /// the number of rows deleted.
    /// </summary>
    Task<int> CleanupExpiredRefreshTokensAsync(TimeSpan retention, CancellationToken cancellationToken = default);
}
