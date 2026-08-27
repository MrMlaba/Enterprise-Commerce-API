using EnterpriseCommerce.Domain.Entities;

namespace EnterpriseCommerce.Tests.Unit.Domain;

public class RefreshTokenTests
{
    private static RefreshToken CreateToken(DateTimeOffset? expiresAt = null) => new()
    {
        UserId = Guid.NewGuid(),
        TokenHash = "hash",
        ExpiresAt = expiresAt ?? DateTimeOffset.UtcNow.AddDays(7)
    };

    [Fact]
    public void NewToken_IsActive()
    {
        var token = CreateToken();

        Assert.True(token.IsActive);
        Assert.False(token.IsExpired);
    }

    [Fact]
    public void ExpiredToken_IsNotActive()
    {
        var token = CreateToken(DateTimeOffset.UtcNow.AddSeconds(-1));

        Assert.True(token.IsExpired);
        Assert.False(token.IsActive);
    }

    [Fact]
    public void Revoke_MakesTokenInactive_AndRecordsReplacement()
    {
        var token = CreateToken();

        token.Revoke("new-token-hash");

        Assert.False(token.IsActive);
        Assert.NotNull(token.RevokedAt);
        Assert.Equal("new-token-hash", token.ReplacedByTokenHash);
    }
}
