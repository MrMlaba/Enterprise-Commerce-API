namespace EnterpriseCommerce.Domain.Exceptions;

public sealed class InsufficientStockException : DomainException
{
    public InsufficientStockException(string sku, int requested, int available)
        : base($"Insufficient stock for SKU '{sku}': requested {requested}, available {available}.")
    {
    }
}
