using EnterpriseCommerce.Application.DTOs.Orders;
using EnterpriseCommerce.Domain.Entities;

namespace EnterpriseCommerce.Application.Mapping;

public static class OrderMappings
{
    // A plain method, not an Expression<Func<...>> LINQ projection like the other mappings: Order's
    // ShippingAddress is an EF Core Complex Type, and projecting through one from a .Select() hits a
    // known limitation in EF Core's InMemory provider (works fine against real Postgres). Mapping
    // after materializing the entity — Order + Items, via .Include() — sidesteps it entirely and is
    // provider-agnostic. Pagination still happens at the database level (see OrderService); only the
    // already-selected page of orders gets materialized before this runs.
    public static OrderDto ToDto(Order order) => new()
    {
        Id = order.Id,
        UserId = order.UserId,
        OrderNumber = order.OrderNumber,
        Status = order.Status,
        Subtotal = order.Subtotal,
        Total = order.Total,
        Currency = order.Currency,
        ShippingAddress = new AddressDto
        {
            Street = order.ShippingAddress.Street,
            City = order.ShippingAddress.City,
            State = order.ShippingAddress.State,
            PostalCode = order.ShippingAddress.PostalCode,
            Country = order.ShippingAddress.Country
        },
        Items = order.Items.Select(i => new OrderItemDto
        {
            ProductId = i.ProductId,
            ProductName = i.ProductName,
            Sku = i.Sku,
            UnitPrice = i.UnitPrice,
            Quantity = i.Quantity,
            LineTotal = i.UnitPrice * i.Quantity
        }).ToList(),
        CancelledAt = order.CancelledAt,
        CancellationReason = order.CancellationReason,
        CreatedAt = order.CreatedAt
    };
}
