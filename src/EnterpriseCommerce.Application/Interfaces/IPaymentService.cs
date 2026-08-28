using EnterpriseCommerce.Application.DTOs.Payments;

namespace EnterpriseCommerce.Application.Interfaces;

public interface IPaymentService
{
    /// <summary>
    /// Charges the order's server-computed Total via IPaymentGateway. Retrying after a failed
    /// attempt re-uses the same Payment row (one per order — see PaymentConfiguration) rather than
    /// creating a second one. On success, confirms the order if it's still Pending.
    /// </summary>
    Task<PaymentDto> CreatePaymentAsync(Guid orderId, Guid userId, bool isPrivileged, CancellationToken cancellationToken = default);

    /// <summary>Same ownership rule as OrderService: customers may only fetch their own order's payment; Admin/Manager may fetch any.</summary>
    Task<PaymentDto> GetPaymentByIdAsync(Guid paymentId, Guid userId, bool isPrivileged, CancellationToken cancellationToken = default);
}
