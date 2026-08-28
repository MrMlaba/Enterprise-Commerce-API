using System.Text.Json;
using System.Text.Json.Serialization;
using EnterpriseCommerce.Application.DTOs.Audit;
using EnterpriseCommerce.Application.DTOs.Common;
using EnterpriseCommerce.Application.Interfaces;
using EnterpriseCommerce.Application.Mapping;
using EnterpriseCommerce.Domain.Entities;

namespace EnterpriseCommerce.Application.Services;

public class AuditService : IAuditService
{
    // Enums serialize as their name (e.g. "Failed"), not a bare number, matching how the rest of the
    // API represents them (see JsonStringEnumConverter registered globally in Program.cs).
    private static readonly JsonSerializerOptions JsonOptions = new() { Converters = { new JsonStringEnumConverter() } };

    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public AuditService(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task LogAsync(
        string action,
        string entityName,
        string entityId,
        object? oldValues = null,
        object? newValues = null,
        Guid? userId = null,
        string? userName = null,
        CancellationToken cancellationToken = default)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            UserId = userId ?? _currentUser.UserId,
            UserName = userName ?? _currentUser.Email,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            OldValues = oldValues is null ? null : JsonSerializer.Serialize(oldValues, JsonOptions),
            NewValues = newValues is null ? null : JsonSerializer.Serialize(newValues, JsonOptions),
            IpAddress = _currentUser.IpAddress
        });

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<AuditLogDto>> GetPagedAsync(AuditLogQueryParameters query, CancellationToken cancellationToken = default)
    {
        var logs = _db.AuditLogs.AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.EntityName))
            logs = logs.Where(a => a.EntityName == query.EntityName);

        if (!string.IsNullOrWhiteSpace(query.EntityId))
            logs = logs.Where(a => a.EntityId == query.EntityId);

        if (query.UserId.HasValue)
            logs = logs.Where(a => a.UserId == query.UserId.Value);

        if (!string.IsNullOrWhiteSpace(query.Action))
            logs = logs.Where(a => a.Action == query.Action);

        if (query.From.HasValue)
            logs = logs.Where(a => a.Timestamp >= query.From.Value);

        if (query.To.HasValue)
            logs = logs.Where(a => a.Timestamp <= query.To.Value);

        logs = logs.OrderByDescending(a => a.Timestamp);

        var projected = logs.Select(AuditMappings.ToDto);
        return await PagedResult<AuditLogDto>.CreateAsync(projected, query.Page, query.PageSize, cancellationToken);
    }
}
