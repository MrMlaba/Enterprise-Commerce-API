namespace EnterpriseCommerce.Application.DTOs.Audit;

// Validated by AuditLogQueryParametersValidator (Application/Validators/Audit).
public class AuditLogQueryParameters
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;

    public string? EntityName { get; init; }
    public string? EntityId { get; init; }
    public Guid? UserId { get; init; }
    public string? Action { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
}
