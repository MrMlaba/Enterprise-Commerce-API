using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using EnterpriseCommerce.Infrastructure.Authentication;
using Microsoft.Extensions.Options;

namespace EnterpriseCommerce.Tests.Unit.Infrastructure;

public class JwtTokenServiceTests
{
    private static JwtTokenService CreateService(JwtOptions? options = null)
    {
        options ??= new JwtOptions
        {
            Secret = "unit-test-secret-at-least-32-bytes-long-for-hs256!!",
            Issuer = "TestIssuer",
            Audience = "TestAudience",
            AccessTokenExpirationMinutes = 15,
            RefreshTokenExpirationDays = 7
        };

        return new JwtTokenService(Options.Create(options));
    }

    private static ApplicationUser CreateUser() => new()
    {
        Id = Guid.NewGuid(),
        Email = "test@example.com",
        FirstName = "Ada",
        LastName = "Lovelace"
    };

    [Fact]
    public void GenerateAccessToken_IncludesExpectedClaims()
    {
        var service = CreateService();
        var user = CreateUser();

        var (token, _) = service.GenerateAccessToken(user, ["Admin", "Manager"]);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Equal(user.Id.ToString(), jwt.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Sub).Value);
        Assert.Equal(user.Email, jwt.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Email).Value);
        Assert.Equal(["Admin", "Manager"], jwt.Claims.Where(c => c.Type == ClaimTypes.Role).Select(c => c.Value).ToArray());
        Assert.Equal("TestIssuer", jwt.Issuer);
        Assert.Contains("TestAudience", jwt.Audiences);
    }

    [Fact]
    public void GenerateAccessToken_ExpiresAtMatchesConfiguredMinutes()
    {
        var service = CreateService(new JwtOptions
        {
            Secret = "unit-test-secret-at-least-32-bytes-long-for-hs256!!",
            Issuer = "TestIssuer",
            Audience = "TestAudience",
            AccessTokenExpirationMinutes = 30
        });

        var (_, expiresAt) = service.GenerateAccessToken(CreateUser(), []);

        Assert.True(expiresAt <= DateTimeOffset.UtcNow.AddMinutes(30).AddSeconds(5));
        Assert.True(expiresAt >= DateTimeOffset.UtcNow.AddMinutes(30).AddSeconds(-5));
    }

    [Fact]
    public void GenerateRefreshToken_ProducesUniqueTokensEachCall()
    {
        var service = CreateService();

        var first = service.GenerateRefreshToken();
        var second = service.GenerateRefreshToken();

        Assert.NotEqual(first.Token, second.Token);
        Assert.NotEqual(first.TokenHash, second.TokenHash);
    }

    [Fact]
    public void GenerateRefreshToken_TokenHashMatchesHashToken()
    {
        var service = CreateService();

        var (token, tokenHash, _) = service.GenerateRefreshToken();

        Assert.Equal(tokenHash, service.HashToken(token));
    }

    [Fact]
    public void HashToken_IsDeterministic()
    {
        var service = CreateService();

        Assert.Equal(service.HashToken("same-input"), service.HashToken("same-input"));
        Assert.NotEqual(service.HashToken("input-a"), service.HashToken("input-b"));
    }
}
