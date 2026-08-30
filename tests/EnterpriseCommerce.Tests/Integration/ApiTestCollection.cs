namespace EnterpriseCommerce.Tests.Integration;

// xUnit runs classes within one collection sequentially and shares a single CustomWebApplicationFactory
// (and therefore one SQLite in-memory database and one HttpClient token cache) across all of them —
// intentional, not a fixture-sharing oversight; see CustomWebApplicationFactory's own comments.
[CollectionDefinition(nameof(ApiTestCollection))]
public class ApiTestCollection : ICollectionFixture<CustomWebApplicationFactory>
{
}
