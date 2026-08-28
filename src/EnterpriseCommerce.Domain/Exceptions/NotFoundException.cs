namespace EnterpriseCommerce.Domain.Exceptions;

public sealed class NotFoundException : DomainException
{
    public string EntityName { get; }

    public NotFoundException(string entityName, object key)
        : base($"{entityName} with identifier '{key}' was not found.")
    {
        EntityName = entityName;
    }
}
