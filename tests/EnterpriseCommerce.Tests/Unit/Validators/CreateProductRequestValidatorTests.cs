using EnterpriseCommerce.Application.DTOs.Products;
using EnterpriseCommerce.Application.Validators.Products;
using EnterpriseCommerce.Domain.Enums;

namespace EnterpriseCommerce.Tests.Unit.Validators;

public class CreateProductRequestValidatorTests
{
    private readonly CreateProductRequestValidator _sut = new();

    private static CreateProductRequest ValidRequest(string sku) => new()
    {
        Name = "Wireless Mouse",
        Description = "A wireless mouse.",
        Sku = sku,
        Price = 29.99m,
        CategoryId = Guid.NewGuid(),
        Status = ProductStatus.Active
    };

    [Theory]
    [InlineData("WM-1000")]
    [InlineData("SKU123")]
    [InlineData("abc-DEF-456")]
    public async Task Validate_SkuContainsOnlyLettersNumbersHyphens_Succeeds(string sku)
    {
        var result = await _sut.ValidateAsync(ValidRequest(sku));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("WM 1000")]
    [InlineData("SKU_123")]
    [InlineData("sku#456")]
    [InlineData("sku/456")]
    public async Task Validate_SkuContainsDisallowedCharacters_Fails(string sku)
    {
        var result = await _sut.ValidateAsync(ValidRequest(sku));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e =>
            e.PropertyName == nameof(CreateProductRequest.Sku) &&
            e.ErrorMessage == "SKU may only contain letters, numbers, and hyphens.");
    }

    [Fact]
    public async Task Validate_EmptySku_FailsWithNotEmptyError()
    {
        var result = await _sut.ValidateAsync(ValidRequest(string.Empty));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateProductRequest.Sku));
    }

    [Fact]
    public async Task Validate_ZeroPrice_Fails()
    {
        var request = ValidRequest("WM-1000");
        var result = await _sut.ValidateAsync(new CreateProductRequest
        {
            Name = request.Name,
            Description = request.Description,
            Sku = request.Sku,
            Price = 0m,
            CategoryId = request.CategoryId,
            Status = request.Status
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e =>
            e.PropertyName == nameof(CreateProductRequest.Price) &&
            e.ErrorMessage == "price must be greater than zero.");
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("EUR")]
    [InlineData("ZAR")]
    public async Task Validate_SupportedCurrency_Succeeds(string currency)
    {
        var request = ValidRequest("WM-1000");
        var result = await _sut.ValidateAsync(new CreateProductRequest
        {
            Name = request.Name,
            Description = request.Description,
            Sku = request.Sku,
            Price = request.Price,
            Currency = currency,
            CategoryId = request.CategoryId,
            Status = request.Status
        });

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("XYZ")]
    [InlineData("usd")]
    [InlineData("")]
    public async Task Validate_UnsupportedCurrency_Fails(string currency)
    {
        var request = ValidRequest("WM-1000");
        var result = await _sut.ValidateAsync(new CreateProductRequest
        {
            Name = request.Name,
            Description = request.Description,
            Sku = request.Sku,
            Price = request.Price,
            Currency = currency,
            CategoryId = request.CategoryId,
            Status = request.Status
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateProductRequest.Currency));
    }
}
