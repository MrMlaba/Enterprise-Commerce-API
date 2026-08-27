namespace EnterpriseCommerce.Domain.Exceptions;

/// <summary>Wrong email/password, or an invalid/expired/revoked refresh token.</summary>
public sealed class InvalidCredentialsException : DomainException
{
    public InvalidCredentialsException(string message) : base(message)
    {
    }
}
