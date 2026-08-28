using EnterpriseCommerce.Application.Interfaces;

namespace EnterpriseCommerce.Tests.Unit.Application;

/// <summary>Controllable IPaymentGateway double — unlike the production FakePaymentGateway (which always succeeds), this can simulate a failed charge so PaymentService's failure path is testable.</summary>
internal class TestPaymentGateway : IPaymentGateway
{
    public bool ShouldSucceed { get; set; } = true;
    public int ChargeCallCount { get; private set; }

    public Task<PaymentGatewayResult> ChargeAsync(decimal amount, Guid orderId, CancellationToken cancellationToken = default)
    {
        ChargeCallCount++;

        return Task.FromResult(ShouldSucceed
            ? new PaymentGatewayResult(true, $"TEST-REF-{ChargeCallCount}", null)
            : new PaymentGatewayResult(false, null, "Card declined"));
    }
}
