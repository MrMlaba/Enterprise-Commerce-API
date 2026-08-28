using EnterpriseCommerce.Domain.Enums;

namespace EnterpriseCommerce.Application.DTOs.Orders;

// Validated by OrderQueryParametersValidator (Application/Validators/Orders).
public class OrderQueryParameters
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public OrderStatus? Status { get; init; }
}
