using EnterpriseCommerce.Application.Interfaces;

namespace EnterpriseCommerce.Infrastructure.ExternalServices;

/// <summary>
/// Stands in for a real payment processor so the rest of the system (Order/Payment, PaymentService,
/// the API) can be built and demoed without one. Always succeeds — it exists to unblock the order
/// flow, not to simulate a flaky gateway; the failure path is exercised via a controllable test
/// double in PaymentServiceTests instead. A real provider (e.g. Stripe) implements the same
/// IPaymentGateway interface and swaps in via DI with no other code changes — see AddInfrastructure.
/// </summary>
public class FakePaymentGateway : IPaymentGateway
{
    public Task<PaymentGatewayResult> ChargeAsync(decimal amount, Guid orderId, CancellationToken cancellationToken = default)
    {
        var reference = $"FAKE-{Guid.NewGuid():N}";
        return Task.FromResult(new PaymentGatewayResult(Succeeded: true, ProviderReference: reference, FailureReason: null));
    }
}
