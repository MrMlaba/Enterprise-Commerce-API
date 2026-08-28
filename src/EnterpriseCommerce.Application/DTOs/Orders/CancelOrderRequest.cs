using System.ComponentModel.DataAnnotations;

namespace EnterpriseCommerce.Application.DTOs.Orders;

public class CancelOrderRequest
{
    [MaxLength(500)]
    public string? Reason { get; init; }
}
