using System.ComponentModel.DataAnnotations;
using EnterpriseCommerce.Domain.Enums;

namespace EnterpriseCommerce.Application.DTOs.Orders;

public class OrderQueryParameters
{
    [Range(1, int.MaxValue, ErrorMessage = "page must be at least 1.")]
    public int Page { get; init; } = 1;

    [Range(1, 100, ErrorMessage = "pageSize must be between 1 and 100.")]
    public int PageSize { get; init; } = 20;

    public OrderStatus? Status { get; init; }
}
