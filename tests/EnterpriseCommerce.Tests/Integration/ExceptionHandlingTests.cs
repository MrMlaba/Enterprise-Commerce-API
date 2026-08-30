using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace EnterpriseCommerce.Tests.Integration;

/// <summary>
/// Confirms DomainExceptionHandler + IProblemDetailsService + the CustomizeProblemDetails traceId
/// callback are actually wired together end to end — Application-layer unit tests throw and catch
/// NotFoundException directly; none of them ever go through IExceptionHandler at all.
/// </summary>
public class ExceptionHandlingTests : IntegrationTestBase
{
    public ExceptionHandlingTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetProduct_NonExistentId_ReturnsNotFoundWithEnrichedTitleAndTraceId()
    {
        var response = await Client.GetAsync($"/api/v1/products/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Product not found", body.GetProperty("title").GetString());
        Assert.False(string.IsNullOrEmpty(body.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task GetOrder_NonExistentId_AsAuthenticatedCustomer_ReturnsNotFound()
    {
        var token = await Factory.LoginAsync("customer@enterprisecommerce.dev", "Customer123!");
        Client.DefaultRequestHeaders.Authorization = new("Bearer", token);

        var response = await Client.GetAsync($"/api/v1/orders/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Order not found", body.GetProperty("title").GetString());
    }
}
