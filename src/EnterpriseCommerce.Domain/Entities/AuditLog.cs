namespace EnterpriseCommerce.Domain.Entities;

/// <summary>
/// Immutable record of a significant action taken in the system. Deliberately does not inherit
/// BaseEntity's CreatedAt/UpdatedAt — an audit log entry is written once and never updated.
/// </summary>
public class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? UserId { get; set; }

    /// <summary>Denormalized so the log stays readable even if the user account is later deleted.</summary>
    public string? UserName { get; set; }

    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;

    /// <summary>JSON snapshots of the changed values only — not the full entity, to avoid storing unnecessary data.</summary>
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }

    public string? IpAddress { get; set; }
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
}
