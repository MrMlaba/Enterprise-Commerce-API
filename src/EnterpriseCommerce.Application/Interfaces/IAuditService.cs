using EnterpriseCommerce.Application.DTOs.Audit;
using EnterpriseCommerce.Application.DTOs.Common;

namespace EnterpriseCommerce.Application.Interfaces;

/// <summary>
/// Explicit audit-trail writer for events that entity change-tracking can't capture — chiefly Auth
/// (login/register/failed login), where the request is anonymous and there's often no persisted
/// entity change at all (a failed login writes nothing to the database on its own). Product, Category,
/// Warehouse, Order, and Payment don't need this: their create/update/delete history is captured
/// automatically by AuditingSaveChangesInterceptor (Infrastructure) in the same SaveChanges call that
/// persists the change itself, with no explicit call required anywhere in those services.
/// </summary>
public interface IAuditService
{
    /// <summary>
    /// userId/userName default to the current authenticated caller (via ICurrentUserService) when not
    /// supplied — pass them explicitly for actions taken before/without an authenticated principal on
    /// the current request (e.g. AuthService logging the user who just logged in or registered).
    /// </summary>
    Task LogAsync(
        string action,
        string entityName,
        string entityId,
        object? oldValues = null,
        object? newValues = null,
        Guid? userId = null,
        string? userName = null,
        CancellationToken cancellationToken = default);

    Task<PagedResult<AuditLogDto>> GetPagedAsync(AuditLogQueryParameters query, CancellationToken cancellationToken = default);
}
