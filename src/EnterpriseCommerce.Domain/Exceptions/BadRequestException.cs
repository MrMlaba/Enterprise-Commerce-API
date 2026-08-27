namespace EnterpriseCommerce.Domain.Exceptions;

/// <summary>Catch-all for input that's semantically invalid but doesn't fit a more specific domain exception.</summary>
public sealed class BadRequestException : DomainException
{
    public BadRequestException(string message) : base(message)
    {
    }
}
