using System.ComponentModel.DataAnnotations;

namespace EnterpriseCommerce.Application.DTOs.Payments;

// No amount field here on purpose — the charged amount is always the order's server-computed Total,
// never something the client supplies. See PaymentService.CreatePaymentAsync.
public class CreatePaymentRequest
{
    [Required]
    public Guid OrderId { get; init; }
}
