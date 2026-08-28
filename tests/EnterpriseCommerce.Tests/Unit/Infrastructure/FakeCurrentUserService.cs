using EnterpriseCommerce.Application.Interfaces;

namespace EnterpriseCommerce.Tests.Unit.Infrastructure;

internal class FakeCurrentUserService : ICurrentUserService
{
    public Guid? UserId { get; set; }
    public string? Email { get; set; }
    public bool IsAuthenticated { get; set; } = true;
    public IReadOnlyCollection<string> Roles { get; set; } = [];
    public string? IpAddress { get; set; } = "127.0.0.1";

    public bool IsInRole(string role) => Roles.Contains(role);
}
