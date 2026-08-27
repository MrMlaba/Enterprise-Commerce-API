using System.ComponentModel.DataAnnotations;

namespace EnterpriseCommerce.Application.DTOs.Auth;

// Uses DataAnnotations for now so [ApiController]'s automatic model validation gives immediate
// 400 responses. Phase 10 replaces this with FluentValidation across all DTOs, including this one.
public class RegisterRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required, MinLength(8), MaxLength(128)]
    public string Password { get; init; } = string.Empty;

    [Required, MaxLength(100)]
    public string FirstName { get; init; } = string.Empty;

    [Required, MaxLength(100)]
    public string LastName { get; init; } = string.Empty;
}
