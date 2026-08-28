using System.ComponentModel.DataAnnotations;

namespace EnterpriseCommerce.Application.DTOs.Inventory;

public class WarehouseDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Code { get; init; } = string.Empty;
    public string? Address { get; init; }
    public bool IsActive { get; init; }
}

public class CreateWarehouseRequest
{
    [Required, MaxLength(200)]
    public string Name { get; init; } = string.Empty;

    [Required, MaxLength(32)]
    public string Code { get; init; } = string.Empty;

    [MaxLength(500)]
    public string? Address { get; init; }
}
