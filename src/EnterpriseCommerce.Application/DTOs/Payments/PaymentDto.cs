using EnterpriseCommerce.Domain.Enums;

namespace EnterpriseCommerce.Application.DTOs.Payments;

public class PaymentDto
{
    public Guid Id { get; init; }
    public Guid OrderId { get; init; }

    /// <summary>Always Order.Total, snapshotted at charge time — never a client-supplied amount.</summary>
    public decimal Amount { get; init; }

    public string Currency { get; init; } = string.Empty;

    public PaymentStatus Status { get; init; }
    public string Provider { get; init; } = string.Empty;
    public string? ProviderReference { get; init; }
    public DateTimeOffset? ProcessedAt { get; init; }
    public string? FailureReason { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
