using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace EnterpriseCommerce.Tests.Integration;

/// <summary>
/// Drives Auth through real HTTP requests against the real DI-wired pipeline — JWT bearer
/// authentication, role-based authorization policies, and routing all get exercised together here in
/// a way no Application-layer unit test (which never touches Program.cs's middleware pipeline) can.
/// </summary>
public class AuthEndpointsTests : IntegrationTestBase
{
    public AuthEndpointsTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Register_ValidRequest_ReturnsCreatedWithTokens()
    {
        var email = $"{Unique("register")}@example.com";

        var response = await Client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email, password = "Password1", firstName = "Integration", lastName = "Test"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrEmpty(body.GetProperty("accessToken").GetString()));
        Assert.Equal(email, body.GetProperty("user").GetProperty("email").GetString());
    }

    [Fact]
    public async Task Register_DuplicateEmail_ReturnsConflict()
    {
        var email = $"{Unique("dup")}@example.com";
        var request = new { email, password = "Password1", firstName = "A", lastName = "B" };

        await Client.PostAsJsonAsync("/api/v1/auth/register", request);
        var second = await Client.PostAsJsonAsync("/api/v1/auth/register", request);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsUnauthorizedProblemDetails()
    {
        var response = await Client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "customer@enterprisecommerce.dev", password = "definitely-wrong"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Unauthorized", body.GetProperty("title").GetString());
    }

    [Fact]
    public async Task ProtectedEndpoint_NoToken_ReturnsUnauthorized()
    {
        var response = await Client.GetAsync("/api/v1/users/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AdminOnlyEndpoint_AsCustomer_ReturnsForbidden()
    {
        var token = await Factory.LoginAsync("customer@enterprisecommerce.dev", "Customer123!");
        Client.DefaultRequestHeaders.Authorization = new("Bearer", token);

        var response = await Client.GetAsync("/api/v1/auditlogs");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AdminOnlyEndpoint_AsAdmin_ReturnsOk()
    {
        var token = await Factory.LoginAsync("admin@enterprisecommerce.dev", "Admin123!");
        Client.DefaultRequestHeaders.Authorization = new("Bearer", token);

        var response = await Client.GetAsync("/api/v1/auditlogs");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
