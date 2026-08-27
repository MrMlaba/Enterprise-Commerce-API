using EnterpriseCommerce.Domain.Enums;

namespace EnterpriseCommerce.Domain.Entities;

public class Payment : BaseEntity
{
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public decimal Amount { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    /// <summary>Name of the provider that processed this payment (e.g. "Fake" today, "Stripe" later).</summary>
    public string Provider { get; set; } = string.Empty;
    public string? ProviderReference { get; set; }
    public DateTimeOffset? ProcessedAt { get; set; }
    public string? FailureReason { get; set; }
}
