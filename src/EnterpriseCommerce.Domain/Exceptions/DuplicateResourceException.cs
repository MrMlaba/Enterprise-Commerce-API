namespace EnterpriseCommerce.Domain.Exceptions;

public sealed class DuplicateResourceException : DomainException
{
    public DuplicateResourceException(string message) : base(message)
    {
    }
}
