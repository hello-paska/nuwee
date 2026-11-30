using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Shop.IntegrationTests.Lab08;

/// <summary>
/// ЛР 8. API-тести демонстраційного сервісу замовлень.
/// Застосунок піднімається в пам'яті (WebApplicationFactory), HTTP-контракт перевіряється повністю:
/// статус, заголовки, тіло відповіді, формат помилок (RFC 7807 problem+json).
/// </summary>
[Trait("Category", "Integration")]
public class OrdersApiTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task GetCustomer_ReturnsExpectedContract()
    {
        using var response = await _client.GetAsync("api/customers/42");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(42, json.RootElement.GetProperty("id").GetInt32());
        Assert.Equal("Ігор Петренко", json.RootElement.GetProperty("name").GetString());
        Assert.Equal("ihor@example.test", json.RootElement.GetProperty("email").GetString());
    }

    [Fact]
    public async Task GetCustomer_Unknown_Returns404ProblemDetails()
    {
        using var response = await _client.GetAsync("api/customers/999");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(404, json.RootElement.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task GetCustomer_NonNumericId_Returns404()
    {
        using var response = await _client.GetAsync("api/customers/abc");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PostOrder_Valid_Returns201WithLocationAndCalculatedTotal()
    {
        var request = new { customerId = 42, lines = new[] { new { sku = "BOOK-001", quantity = 2 }, new { sku = "PEN-002", quantity = 1 } } };

        using var response = await _client.PostAsJsonAsync("api/orders", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;
        Assert.True(root.GetProperty("id").GetInt32() > 0);
        Assert.Equal(42, root.GetProperty("customerId").GetInt64());
        Assert.Equal(725.50m, root.GetProperty("total").GetDecimal());   // 2×350 + 25.50
        Assert.Equal("Created", root.GetProperty("status").GetString());
        Assert.Equal(2, root.GetProperty("lines").GetArrayLength());
        Assert.EndsWith($"/api/orders/{root.GetProperty("id").GetInt32()}", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task PostOrder_ThenGetByLocation_ReturnsSameOrder()
    {
        using var created = await _client.PostAsJsonAsync("api/orders", new { customerId = 1, lines = new[] { new { sku = "MUG-003", quantity = 3 } } });
        var createdBody = await created.Content.ReadAsStringAsync();

        using var fetched = await _client.GetAsync(created.Headers.Location);

        Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);
        Assert.Equal(createdBody, await fetched.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task GetOrder_Unknown_Returns404()
    {
        using var response = await _client.GetAsync("api/orders/100000");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    public static TheoryData<string, string> InvalidOrders => new()
    {
        { """{"customerId":999,"lines":[{"sku":"BOOK-001","quantity":1}]}""", "customerId" },
        { """{"customerId":0,"lines":[{"sku":"BOOK-001","quantity":1}]}""", "customerId" },
        { """{"customerId":42,"lines":[]}""", "lines" },
        { """{"customerId":42}""", "lines" },
        { """{"customerId":42,"lines":[{"sku":"NOPE","quantity":1}]}""", "lines[0].sku" },
        { """{"customerId":42,"lines":[{"quantity":1}]}""", "lines[0].sku" },
        { """{"customerId":42,"lines":[{"sku":"BOOK-001","quantity":0}]}""", "lines[0].quantity" },
        { """{"customerId":42,"lines":[{"sku":"BOOK-001","quantity":101}]}""", "lines[0].quantity" },
        { """{"customerId":42,"lines":[{"sku":"BOOK-001","quantity":1},{"sku":"PEN-002","quantity":-5}]}""", "lines[1].quantity" },
    };

    [Theory]
    [MemberData(nameof(InvalidOrders))]
    public async Task PostOrder_Invalid_Returns400WithFieldError(string body, string expectedField)
    {
        using var response = await _client.PostAsync("api/orders", new StringContent(body, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.GetProperty("errors").TryGetProperty(expectedField, out _),
            $"Очікували помилку для поля '{expectedField}', отримали: {json.RootElement.GetProperty("errors")}");
    }

    [Fact]
    public async Task PostOrder_MaxQuantityBoundary_IsAccepted()
    {
        using var response = await _client.PostAsJsonAsync("api/orders", new { customerId = 42, lines = new[] { new { sku = "PEN-002", quantity = 100 } } });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task PostOrder_MalformedJson_Returns400()
    {
        using var response = await _client.PostAsync("api/orders", new StringContent("{ not json", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostOrder_WrongContentType_Returns415()
    {
        using var response = await _client.PostAsync("api/orders", new StringContent("customerId=42", Encoding.UTF8, "text/plain"));
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
    }

    [Fact]
    public async Task GetMe_WithoutCookie_Returns401NotRedirect()
    {
        using var response = await _client.GetAsync("api/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}

/// <summary>Тести, що залежать від стану сховища, отримують власний екземпляр застосунку.</summary>
[Trait("Category", "Integration")]
public class OrdersListApiTests : IDisposable
{
    private readonly WebApplicationFactory<Program> _factory = new();

    [Fact]
    public async Task ListOrders_FiltersByCustomer()
    {
        var client = _factory.CreateClient();
        await client.PostAsJsonAsync("api/orders", new { customerId = 1, lines = new[] { new { sku = "PEN-002", quantity = 1 } } });
        await client.PostAsJsonAsync("api/orders", new { customerId = 42, lines = new[] { new { sku = "PEN-002", quantity = 2 } } });
        await client.PostAsJsonAsync("api/orders", new { customerId = 42, lines = new[] { new { sku = "BOOK-001", quantity = 1 } } });

        var all = await client.GetFromJsonAsync<JsonElement[]>("api/orders");
        var mine = await client.GetFromJsonAsync<JsonElement[]>("api/orders?customerId=42");

        Assert.Equal(3, all!.Length);
        Assert.Equal(2, mine!.Length);
        Assert.All(mine, o => Assert.Equal(42, o.GetProperty("customerId").GetInt64()));
    }

    public void Dispose() => _factory.Dispose();
}
