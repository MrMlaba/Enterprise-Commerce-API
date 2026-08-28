using EnterpriseCommerce.Application.DTOs.Products;
using EnterpriseCommerce.Application.Validators.Products;

namespace EnterpriseCommerce.Tests.Unit.Validators;

public class ProductQueryParametersValidatorTests
{
    private readonly ProductQueryParametersValidator _sut = new();

    [Fact]
    public async Task Validate_MinPriceLessThanMaxPrice_Succeeds()
    {
        var result = await _sut.ValidateAsync(new ProductQueryParameters { MinPrice = 10m, MaxPrice = 50m });

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Validate_MinPriceEqualsMaxPrice_Succeeds()
    {
        var result = await _sut.ValidateAsync(new ProductQueryParameters { MinPrice = 25m, MaxPrice = 25m });

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Validate_MinPriceGreaterThanMaxPrice_Fails()
    {
        var result = await _sut.ValidateAsync(new ProductQueryParameters { MinPrice = 50m, MaxPrice = 10m });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e =>
            e.PropertyName == nameof(ProductQueryParameters.MinPrice) &&
            e.ErrorMessage == "minPrice must be less than or equal to maxPrice.");
    }

    [Fact]
    public async Task Validate_OnlyMinPriceProvided_Succeeds()
    {
        var result = await _sut.ValidateAsync(new ProductQueryParameters { MinPrice = 10m });

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Validate_NegativeMinPrice_Fails()
    {
        var result = await _sut.ValidateAsync(new ProductQueryParameters { MinPrice = -1m });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(ProductQueryParameters.MinPrice));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Validate_PageLessThanOne_Fails(int page)
    {
        var result = await _sut.ValidateAsync(new ProductQueryParameters { Page = page });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(ProductQueryParameters.Page));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task Validate_PageSizeOutOfRange_Fails(int pageSize)
    {
        var result = await _sut.ValidateAsync(new ProductQueryParameters { PageSize = pageSize });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(ProductQueryParameters.PageSize));
    }
}
