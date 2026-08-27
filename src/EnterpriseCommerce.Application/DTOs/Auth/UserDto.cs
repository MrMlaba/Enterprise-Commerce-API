namespace EnterpriseCommerce.Application.DTOs.Auth;

public class UserDto
{
    public Guid Id { get; init; }
    public string Email { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public IReadOnlyCollection<string> Roles { get; init; } = [];
}
