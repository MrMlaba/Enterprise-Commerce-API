using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace EnterpriseCommerce.Tests.Integration;

/// <summary>
/// One full checkout flow driven entirely through real HTTP requests — auth, catalog management,
/// cart, order creation/confirmation, and the audit trail all have to work together correctly for
/// this to pass, in a way no single Application-layer unit test (each of which exercises one service
/// in isolation) can demonstrate on its own.
/// </summary>
public class OrderCheckoutFlowTests : IntegrationTestBase
{
    public OrderCheckoutFlowTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task FullCheckout_CategoryToConfirmedOrder_Succeeds()
    {
        var managerToken = await Factory.LoginAsync("manager@enterprisecommerce.dev", "Manager123!");
        var managerClient = Factory.CreateClient();
        managerClient.DefaultRequestHeaders.Authorization = new("Bearer", managerToken);

        var categoryResponse = await managerClient.PostAsJsonAsync("/api/v1/categories", new
        {
            name = Unique("Checkout Category"), slug = Unique("checkout-cat").ToLowerInvariant()
        });
        Assert.Equal(HttpStatusCode.Created, categoryResponse.StatusCode);
        var categoryId = (await categoryResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();

        var productResponse = await managerClient.PostAsJsonAsync("/api/v1/products", new
        {
            name = "Integration Test Widget", description = "d", sku = Unique("SKU"), price = 25.50m,
            categoryId, status = "Active", images = Array.Empty<object>()
        });
        Assert.Equal(HttpStatusCode.Created, productResponse.StatusCode);
        var product = await productResponse.Content.ReadFromJsonAsync<JsonElement>();
        var productId = product.GetProperty("id").GetString();

        var warehouseResponse = await managerClient.PostAsJsonAsync("/api/v1/warehouses", new
        {
            name = Unique("Warehouse"), code = Unique("WH")[..12]
        });
        Assert.Equal(HttpStatusCode.Created, warehouseResponse.StatusCode);
        var warehouseId = (await warehouseResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();

        var adjustResponse = await managerClient.PostAsJsonAsync("/api/v1/inventory/adjust", new
        {
            productId, warehouseId, quantityChange = 20, reason = "Initial stock"
        });
        Assert.Equal(HttpStatusCode.OK, adjustResponse.StatusCode);

        var customerEmail = $"{Unique("checkout")}@example.com";
        var registerResponse = await Client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email = customerEmail, password = "Password1", firstName = "Check", lastName = "Out"
        });
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);
        var customerToken = (await registerResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString();
        Client.DefaultRequestHeaders.Authorization = new("Bearer", customerToken);

        var cartResponse = await Client.PostAsJsonAsync("/api/v1/cart/items", new { productId, quantity = 2 });
        Assert.Equal(HttpStatusCode.OK, cartResponse.StatusCode);

        var orderResponse = await Client.PostAsJsonAsync("/api/v1/orders", new
        {
            shippingAddress = new { street = "1 Test St", city = "Testville", state = "TS", postalCode = "00000", country = "Testland" }
        });
        Assert.Equal(HttpStatusCode.Created, orderResponse.StatusCode);
        var order = await orderResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Pending", order.GetProperty("status").GetString());
        Assert.Equal(51.00m, order.GetProperty("total").GetDecimal());
        var orderId = order.GetProperty("id").GetString();

        // Stock reserved, not yet decremented.
        var inventoryAfterOrder = await managerClient.GetAsync($"/api/v1/inventory/{productId}");
        var inventoryItemAfterOrder = (await inventoryAfterOrder.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().First();
        Assert.Equal(2, inventoryItemAfterOrder.GetProperty("quantityReserved").GetInt32());
        Assert.Equal(20, inventoryItemAfterOrder.GetProperty("quantityOnHand").GetInt32());

        var confirmResponse = await managerClient.PostAsync($"/api/v1/orders/{orderId}/confirm", null);
        Assert.Equal(HttpStatusCode.OK, confirmResponse.StatusCode);
        var confirmed = await confirmResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Confirmed", confirmed.GetProperty("status").GetString());

        // The customer can also see their own order via the normal GET, ownership rule intact.
        var ownOrderResponse = await Client.GetAsync($"/api/v1/orders/{orderId}");
        Assert.Equal(HttpStatusCode.OK, ownOrderResponse.StatusCode);

        var adminToken = await Factory.LoginAsync("admin@enterprisecommerce.dev", "Admin123!");
        var adminClient = Factory.CreateClient();
        adminClient.DefaultRequestHeaders.Authorization = new("Bearer", adminToken);

        var auditResponse = await adminClient.GetAsync($"/api/v1/auditlogs?entityName=Order&entityId={orderId}");
        Assert.Equal(HttpStatusCode.OK, auditResponse.StatusCode);
        var auditLogs = (await auditResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("items");
        Assert.Equal(2, auditLogs.GetArrayLength()); // Created (Pending) + Updated (Confirmed)
        Assert.Contains(auditLogs.EnumerateArray(), a => a.GetProperty("action").GetString() == "Created");
        Assert.Contains(auditLogs.EnumerateArray(), a => a.GetProperty("action").GetString() == "Updated");
    }
}
