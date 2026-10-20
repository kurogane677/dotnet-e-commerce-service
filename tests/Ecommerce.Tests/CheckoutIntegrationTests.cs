using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ecommerce.Application.Cart;
using Ecommerce.Application.Catalog;
using Ecommerce.Application.Checkout;
using Ecommerce.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Ecommerce.Tests;

public class CheckoutIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public CheckoutIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    private async Task<(HttpClient Client, Guid UserId)> CreateAuthenticatedClientAsync(string emailPrefix)
    {
        var client = _factory.CreateClient();
        var email = $"{emailPrefix}_{Guid.NewGuid():N}@example.com";
        var username = $"{emailPrefix}{Guid.NewGuid():N}"[..15];
        var password = "SecurePassword123!";

        var register = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = $"{emailPrefix} User",
            username = username,
            email = email,
            password = password
        });
        register.EnsureSuccessStatusCode();

        var login = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = email,
            password = password
        });
        login.EnsureSuccessStatusCode();

        using var json = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var token = json.RootElement.GetProperty("data").GetProperty("tokens").GetProperty("accessToken").GetString()!;

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (client, Guid.Empty);
    }

    private async Task<ProductResponse> SeedProductAsync(int stockQty = 10, decimal price = 25000m)
    {
        using var scope = _factory.Services.CreateScope();
        var catalogService = scope.ServiceProvider.GetRequiredService<ICatalogService>();
        var actorId = Guid.NewGuid();
        return await catalogService.CreateProductAsync(
            actorId,
            new CreateProductRequest(
                null,
                $"Checkout Product {Guid.NewGuid():N}",
                "For checkout testing",
                price,
                null,
                stockQty,
                null),
            null);
    }

    [Fact]
    public async Task Checkout_Unauthorized_Returns401()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("Idempotency-Key", Guid.NewGuid().ToString());

        var response = await client.PostAsJsonAsync("/api/checkout", new CheckoutRequest(null));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Checkout_MissingIdempotencyKey_Returns400()
    {
        var (client, _) = await CreateAuthenticatedClientAsync("noidem");
        var response = await client.PostAsJsonAsync("/api/checkout", new CheckoutRequest(null));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Checkout_FromCart_DeductsStock_SnapshotsPrice_ClearsCart()
    {
        var (client, _) = await CreateAuthenticatedClientAsync("cartcheckout");
        var product = await SeedProductAsync(stockQty: 5, price: 15000m);

        // Add to cart
        var addRes = await client.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(product.Id, 2));
        addRes.EnsureSuccessStatusCode();

        // Perform checkout
        var idempotencyKey = Guid.NewGuid().ToString();
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/checkout")
        {
            Content = JsonContent.Create(new CheckoutRequest(null))
        };
        req.Headers.Add("Idempotency-Key", idempotencyKey);

        var checkoutRes = await client.SendAsync(req);
        Assert.Equal(HttpStatusCode.OK, checkoutRes.StatusCode);

        using var json = JsonDocument.Parse(await checkoutRes.Content.ReadAsStringAsync());
        var data = json.RootElement.GetProperty("data");
        Assert.Equal("PENDING", data.GetProperty("status").GetString());
        Assert.Equal(30000m, data.GetProperty("totalAmount").GetDecimal());

        var items = data.GetProperty("items");
        Assert.Equal(1, items.GetArrayLength());
        Assert.Equal(15000m, items[0].GetProperty("unitPrice").GetDecimal());
        Assert.Equal(2, items[0].GetProperty("quantity").GetInt32());

        // Cart should now be empty
        var cartRes = await client.GetAsync("/api/cart");
        using var cartJson = JsonDocument.Parse(await cartRes.Content.ReadAsStringAsync());
        Assert.Equal(0, cartJson.RootElement.GetProperty("data").GetProperty("totalQuantity").GetInt32());

        // Check stock decremented
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        var updatedProduct = await db.Products.FindAsync(product.Id);
        Assert.NotNull(updatedProduct);
        Assert.Equal(3, updatedProduct.StockQty);
    }

    [Fact]
    public async Task Checkout_IdempotentReplay_SameKeyAndPayload_ReturnsSameOrder()
    {
        var (client, _) = await CreateAuthenticatedClientAsync("idemreplay");
        var product = await SeedProductAsync(stockQty: 10, price: 50000m);

        var idempotencyKey = Guid.NewGuid().ToString();
        var checkoutPayload = new CheckoutRequest(null, [new CheckoutItemRequest(product.Id, 2)]);

        // First attempt
        var req1 = new HttpRequestMessage(HttpMethod.Post, "/api/checkout")
        {
            Content = JsonContent.Create(checkoutPayload)
        };
        req1.Headers.Add("Idempotency-Key", idempotencyKey);
        var res1 = await client.SendAsync(req1);
        Assert.Equal(HttpStatusCode.OK, res1.StatusCode);

        using var json1 = JsonDocument.Parse(await res1.Content.ReadAsStringAsync());
        var orderId1 = json1.RootElement.GetProperty("data").GetProperty("id").GetString();

        // Replay attempt with exact same payload
        var req2 = new HttpRequestMessage(HttpMethod.Post, "/api/checkout")
        {
            Content = JsonContent.Create(checkoutPayload)
        };
        req2.Headers.Add("Idempotency-Key", idempotencyKey);
        var res2 = await client.SendAsync(req2);
        Assert.Equal(HttpStatusCode.OK, res2.StatusCode);

        using var json2 = JsonDocument.Parse(await res2.Content.ReadAsStringAsync());
        var orderId2 = json2.RootElement.GetProperty("data").GetProperty("id").GetString();
        Assert.Equal(orderId1, orderId2);

        // Third attempt with differing payload should return 409 Conflict
        var differentPayload = new CheckoutRequest(null, [new CheckoutItemRequest(product.Id, 3)]);
        var req3 = new HttpRequestMessage(HttpMethod.Post, "/api/checkout")
        {
            Content = JsonContent.Create(differentPayload)
        };
        req3.Headers.Add("Idempotency-Key", idempotencyKey);
        var res3 = await client.SendAsync(req3);
        Assert.Equal(HttpStatusCode.Conflict, res3.StatusCode);
    }

    [Fact]
    public async Task Checkout_InsufficientStock_RollsBackAndReturns400()
    {
        var (client, _) = await CreateAuthenticatedClientAsync("nostock");
        var product = await SeedProductAsync(stockQty: 2, price: 10000m);

        var idempotencyKey = Guid.NewGuid().ToString();
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/checkout")
        {
            Content = JsonContent.Create(new CheckoutRequest(null, [new CheckoutItemRequest(product.Id, 5)]))
        };
        req.Headers.Add("Idempotency-Key", idempotencyKey);

        var res = await client.SendAsync(req);
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);

        // Verify stock remains untouched
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        var p = await db.Products.FindAsync(product.Id);
        Assert.NotNull(p);
        Assert.Equal(2, p.StockQty);
    }

    [Fact]
    public async Task Checkout_ConcurrentOrders_PreventsOverselling()
    {
        var product = await SeedProductAsync(stockQty: 1, price: 20000m);

        var (client1, _) = await CreateAuthenticatedClientAsync("buyer1");
        var (client2, _) = await CreateAuthenticatedClientAsync("buyer2");

        var task1 = Task.Run(async () =>
        {
            var req = new HttpRequestMessage(HttpMethod.Post, "/api/checkout")
            {
                Content = JsonContent.Create(new CheckoutRequest(null, [new CheckoutItemRequest(product.Id, 1)]))
            };
            req.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
            return await client1.SendAsync(req);
        });

        var task2 = Task.Run(async () =>
        {
            var req = new HttpRequestMessage(HttpMethod.Post, "/api/checkout")
            {
                Content = JsonContent.Create(new CheckoutRequest(null, [new CheckoutItemRequest(product.Id, 1)]))
            };
            req.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
            return await client2.SendAsync(req);
        });

        var responses = await Task.WhenAll(task1, task2);
        var successCount = responses.Count(r => r.StatusCode == HttpStatusCode.OK);
        var failCount = responses.Count(r => r.StatusCode == HttpStatusCode.BadRequest);

        Assert.Equal(1, successCount);
        Assert.Equal(1, failCount);

        // Final stock must be 0, never negative
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        var p = await db.Products.FindAsync(product.Id);
        Assert.NotNull(p);
        Assert.Equal(0, p.StockQty);
    }
}
