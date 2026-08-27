using EnterpriseCommerce.Domain.Entities;
using EnterpriseCommerce.Domain.Exceptions;

namespace EnterpriseCommerce.Tests.Unit.Domain;

public class CartItemTests
{
    [Fact]
    public void Constructor_SetsQuantity()
    {
        var item = new CartItem(Guid.NewGuid(), Guid.NewGuid(), 3);

        Assert.Equal(3, item.Quantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_NonPositiveQuantity_Throws(int quantity)
    {
        Assert.Throws<InvalidQuantityException>(() => new CartItem(Guid.NewGuid(), Guid.NewGuid(), quantity));
    }

    [Fact]
    public void Increase_AddsToExistingQuantity()
    {
        var item = new CartItem(Guid.NewGuid(), Guid.NewGuid(), 2);

        item.Increase(3);

        Assert.Equal(5, item.Quantity);
    }

    [Fact]
    public void UpdateQuantity_Zero_Throws()
    {
        var item = new CartItem(Guid.NewGuid(), Guid.NewGuid(), 2);

        Assert.Throws<InvalidQuantityException>(() => item.UpdateQuantity(0));
    }
}
