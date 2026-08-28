namespace EnterpriseCommerce.Application.Interfaces;

/// <summary>
/// The swappable boundary between this system and an actual payment processor. PaymentService (the
/// Application-facing service controllers call) depends only on this — swapping the fake
/// implementation (Infrastructure/ExternalServices/FakePaymentGateway) for a real one (e.g. Stripe)
/// later means writing one new class and changing one DI registration, not touching PaymentService,
/// PaymentsController, or the Order/Payment domain model at all.
/// </summary>
public interface IPaymentGateway
{
    Task<PaymentGatewayResult> ChargeAsync(decimal amount, Guid orderId, CancellationToken cancellationToken = default);
}

public record PaymentGatewayResult(bool Succeeded, string? ProviderReference, string? FailureReason);
