namespace EnterpriseCommerce.Tests.Integration;

[Collection(nameof(ApiTestCollection))]
public abstract class IntegrationTestBase
{
    protected readonly CustomWebApplicationFactory Factory;
    protected readonly HttpClient Client;

    protected IntegrationTestBase(CustomWebApplicationFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
    }

    // Every test gets its own uniquely-suffixed data even though the database is shared across the
    // whole collection — cheaper and simpler than resetting/reseeding the database between tests.
    protected static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid():N}";
}
