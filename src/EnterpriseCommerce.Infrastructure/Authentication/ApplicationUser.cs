using Microsoft.AspNetCore.Identity;

namespace EnterpriseCommerce.Infrastructure.Authentication;

/// <summary>
/// ASP.NET Core Identity user. Lives in Infrastructure (not Domain) because it inherits a framework
/// type — Domain entities that need to reference "the user" (Cart, Order, RefreshToken, AuditLog)
/// only ever store the Guid UserId, never a navigation to this class.
/// </summary>
public class ApplicationUser : IdentityUser<Guid>
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
