using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace EnterpriseCommerce.Tests.Integration;

/// <summary>
/// Confirms ValidationFilter, FluentValidation, and ApiBehaviorOptions.SuppressModelStateInvalidFilter
/// are actually wired together correctly in the real DI container — every existing validator test
/// (Unit/Validators) instantiates a validator directly and never touches this pipeline at all.
/// </summary>
public class ValidationPipelineTests : IntegrationTestBase
{
    public ValidationPipelineTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Register_InvalidBody_ReturnsValidationProblemDetailsShape()
    {
        var response = await Client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email = "not-an-email", password = "weak", firstName = "", lastName = "Doe"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Validation failed", body.GetProperty("title").GetString());
        Assert.Equal(400, body.GetProperty("status").GetInt32());
        var errors = body.GetProperty("errors");
        Assert.True(errors.TryGetProperty("email", out _));
        Assert.True(errors.TryGetProperty("password", out _));
        Assert.True(errors.TryGetProperty("firstName", out _));
    }

    [Fact]
    public async Task CreateProduct_InvalidSku_ReturnsValidationError()
    {
        var token = await Factory.LoginAsync("manager@enterprisecommerce.dev", "Manager123!");
        Client.DefaultRequestHeaders.Authorization = new("Bearer", token);

        var categoryResponse = await Client.PostAsJsonAsync("/api/v1/categories", new
        {
            name = Unique("Cat"), slug = Unique("cat").ToLowerInvariant()
        });
        var category = await categoryResponse.Content.ReadFromJsonAsync<JsonElement>();
        var categoryId = category.GetProperty("id").GetString();

        var response = await Client.PostAsJsonAsync("/api/v1/products", new
        {
            name = "Bad Sku Product", description = "d", sku = "bad sku!", price = 10m,
            categoryId, status = "Active", images = Array.Empty<object>()
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("errors").TryGetProperty("sku", out var skuErrors));
        Assert.Contains("letters, numbers, and hyphens", skuErrors[0].GetString());
    }

    [Fact]
    public async Task GetProducts_MinPriceGreaterThanMaxPrice_ReturnsValidationError()
    {
        var response = await Client.GetAsync("/api/v1/products?minPrice=100&maxPrice=10");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("errors").TryGetProperty("minPrice", out _));
    }
}
