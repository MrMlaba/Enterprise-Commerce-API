namespace EnterpriseCommerce.Domain.Exceptions;

public sealed class InvalidQuantityException : DomainException
{
    public InvalidQuantityException(string message) : base(message)
    {
    }
}
