using System.Text.Json;
using System.Text.Json.Serialization;
using EnterpriseCommerce.Application.Interfaces;
using EnterpriseCommerce.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace EnterpriseCommerce.Infrastructure.Data.Interceptors;

/// <summary>
/// Automatically writes an AuditLog row for every insert/update/delete on the entity types in
/// AuditedEntityTypes, appended to the SAME change set SaveChanges is about to persist — no extra
/// round trip, and no risk of a service "forgetting" to log something it should have (the same
/// reasoning already applied to InventoryItem's own guarded stock methods, just at the EF Core layer
/// instead of the domain layer, since capturing "who" requires the current HTTP request).
///
/// Scoped to a curated allowlist rather than every BaseEntity subtype: InventoryItem is deliberately
/// excluded because its stock changes already get a richer, purpose-built trail via InventoryMovement
/// (reason, related order, transfer group — more detail than a generic property diff would capture).
/// Child/join/ephemeral entities (ProductImage, CartItem, OrderItem, RefreshToken) and every Identity
/// table are excluded too — the latter specifically so a password hash can never end up serialized
/// into an audit row. Auth events (login/register/failed login) aren't entity changes this interceptor
/// can see at all and are logged explicitly instead — see IAuditService.
/// </summary>
public class AuditingSaveChangesInterceptor : SaveChangesInterceptor
{
    private static readonly HashSet<Type> AuditedEntityTypes =
    [
        typeof(Product), typeof(Category), typeof(Warehouse), typeof(Order), typeof(Payment)
    ];

    // Bookkeeping columns that change on every save regardless of business intent — including them in
    // the diff would just be noise. RowVersion doubly so: it's the Postgres xmin system column, so it
    // changes on literally every update.
    private static readonly HashSet<string> IgnoredProperties = ["RowVersion", "CreatedAt", "UpdatedAt"];

    private static readonly JsonSerializerOptions JsonOptions = new() { Converters = { new JsonStringEnumConverter() } };

    private readonly ICurrentUserService _currentUser;

    public AuditingSaveChangesInterceptor(ICurrentUserService currentUser)
    {
        _currentUser = currentUser;
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        if (eventData.Context is not null)
            AppendAuditLogs(eventData.Context);

        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null)
            AppendAuditLogs(eventData.Context);

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void AppendAuditLogs(DbContext context)
    {
        var candidates = context.ChangeTracker.Entries()
            .Where(e => AuditedEntityTypes.Contains(e.Entity.GetType()) && e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();

        foreach (var entry in candidates)
        {
            var auditLog = BuildAuditLog(entry);
            if (auditLog is not null)
                context.Set<AuditLog>().Add(auditLog);
        }
    }

    private AuditLog? BuildAuditLog(EntityEntry entry)
    {
        var idProperty = entry.Properties.FirstOrDefault(p => p.Metadata.Name == "Id");
        var entityId = (idProperty?.CurrentValue ?? idProperty?.OriginalValue)?.ToString();
        if (entityId is null)
            return null;

        Dictionary<string, object?>? oldValues = null;
        Dictionary<string, object?>? newValues = null;

        switch (entry.State)
        {
            case EntityState.Added:
                newValues = entry.Properties
                    .Where(p => !IgnoredProperties.Contains(p.Metadata.Name))
                    .ToDictionary(p => p.Metadata.Name, p => p.CurrentValue);
                break;

            case EntityState.Deleted:
                oldValues = entry.Properties
                    .Where(p => !IgnoredProperties.Contains(p.Metadata.Name))
                    .ToDictionary(p => p.Metadata.Name, p => p.OriginalValue);
                break;

            case EntityState.Modified:
                var changed = entry.Properties
                    .Where(p => p.IsModified && !IgnoredProperties.Contains(p.Metadata.Name))
                    .ToList();
                if (changed.Count == 0)
                    return null; // Only ignored bookkeeping columns changed — nothing business-meaningful to log.

                oldValues = changed.ToDictionary(p => p.Metadata.Name, p => p.OriginalValue);
                newValues = changed.ToDictionary(p => p.Metadata.Name, p => p.CurrentValue);
                break;
        }

        return new AuditLog
        {
            UserId = _currentUser.UserId,
            UserName = _currentUser.Email,
            Action = entry.State switch
            {
                EntityState.Added => "Created",
                EntityState.Deleted => "Deleted",
                _ => "Updated"
            },
            EntityName = entry.Entity.GetType().Name,
            EntityId = entityId,
            OldValues = oldValues is null ? null : JsonSerializer.Serialize(oldValues, JsonOptions),
            NewValues = newValues is null ? null : JsonSerializer.Serialize(newValues, JsonOptions),
            IpAddress = _currentUser.IpAddress
        };
    }
}
