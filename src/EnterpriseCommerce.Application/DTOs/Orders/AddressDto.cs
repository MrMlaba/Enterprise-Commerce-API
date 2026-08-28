using System.ComponentModel.DataAnnotations;

namespace EnterpriseCommerce.Application.DTOs.Orders;

public class AddressDto
{
    public string Street { get; init; } = string.Empty;
    public string City { get; init; } = string.Empty;
    public string State { get; init; } = string.Empty;
    public string PostalCode { get; init; } = string.Empty;
    public string Country { get; init; } = string.Empty;
}

public class AddressRequest
{
    [Required, MaxLength(200)]
    public string Street { get; init; } = string.Empty;

    [Required, MaxLength(100)]
    public string City { get; init; } = string.Empty;

    [Required, MaxLength(100)]
    public string State { get; init; } = string.Empty;

    [Required, MaxLength(20)]
    public string PostalCode { get; init; } = string.Empty;

    [Required, MaxLength(100)]
    public string Country { get; init; } = string.Empty;
}
