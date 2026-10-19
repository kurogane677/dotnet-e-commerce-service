using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ecommerce.Application.Catalog;
using Ecommerce.Application.Models.Requests;
using Ecommerce.Domain.Entities.Product;
using Ecommerce.Domain.Entities.User;
using Ecommerce.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Ecommerce.Tests;

public sealed class CatalogSkuIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public CatalogSkuIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task SkuLookup_IsExactCaseInsensitiveAndPublic()
    {
        var product = await AddProductAsync(sku: "SKU-LOOKUP-1", name: "Lookup Product");
        var response = await _client.GetAsync("/api/products/sku/ sku-lookup-1 ".Trim());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.GetProperty("success").GetBoolean());
        Assert.Equal(product.Id, json.RootElement.GetProperty("data").GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task SkuLookup_HidesInactiveDeletedAndMissingProductsWithStandard404()
    {
        await AddProductAsync(sku: "SKU-INACTIVE-1", name: "Inactive", active: false);
        await AddProductAsync(sku: "SKU-DELETED-1", name: "Deleted", deleted: true);

        foreach (var sku in new[] { "SKU-INACTIVE-1", "SKU-DELETED-1", "SKU-MISSING-1" })
        {
            var response = await _client.GetAsync($"/api/products/sku/{sku}");
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.False(json.RootElement.GetProperty("success").GetBoolean());
            Assert.Equal("Resource not found", json.RootElement.GetProperty("message").GetString());
            Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("traceId").GetString()));
        }
    }

    [Fact]
    public async Task ProductCreate_IdempotencyReplaysSamePayloadAndRejectsDifferentPayload()
    {
        using var scope = _factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ICatalogService>();
        var actor = Guid.NewGuid();
        var firstRequest = new CreateProductRequest(null, "Idempotent Product", "Description", 10m, "IDEMP-1", 2, null);

        var first = await service.CreateProductAsync(actor, firstRequest, "request-key");
        var replay = await service.CreateProductAsync(actor, firstRequest, "request-key");

        Assert.Equal(first.Id, replay.Id);
        await Assert.ThrowsAsync<Ecommerce.Common.Errors.ConflictException>(() => service.CreateProductAsync(actor, firstRequest with { Price = 11m }, "request-key"));
    }

    [Fact]
    public async Task ProductCreate_ConcurrentSameKey_IsIdempotentAndSafe()
    {
        var actor = Guid.NewGuid();
        var request = new CreateProductRequest(null, "Concurrent Product", "Desc", 15m, "CONCUR-1", 5, null);

        var tasks = Enumerable.Range(0, 3).Select(async _ =>
        {
            using var scope = _factory.Services.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<ICatalogService>();
            return await service.CreateProductAsync(actor, request, "concurrent-key");
        });

        var results = await Task.WhenAll(tasks);
        Assert.All(results, r => Assert.Equal(results[0].Id, r.Id));

        using var verifyScope = _factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<DatabaseContext>();
        Assert.Equal(1, db.Products.Count(p => p.IdempotencyActorId == actor && p.IdempotencyKey == "concurrent-key"));
    }

    [Fact]
    public async Task ProductCreate_ViaHttp_WithIdempotencyHeader_ReplaysAndRejectsConflict()
    {
        var email = $"seller-{Guid.NewGuid():N}@example.com";
        await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { fullName = "Seller User", username = $"s{Guid.NewGuid():N}"[..15], email = email, password = "SecurePassword123!" });

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
            var user = db.Users.First(u => u.Email == email);
            var sellerRole = db.Roles.FirstOrDefault(r => r.Name == "SELLER") ?? new Roles { Id = Guid.NewGuid(), Name = "SELLER" };
            if (!db.Roles.Any(r => r.Name == "SELLER")) db.Roles.Add(sellerRole);
            db.UserRoles.Add(new UserRoles { UserId = user.Id, RoleId = sellerRole.Id });
            await db.SaveChangesAsync();
        }

        var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest { email = email, password = "SecurePassword123!" });
        using var loginJson = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var token = loginJson.RootElement.GetProperty("data").GetProperty("tokens").GetProperty("accessToken").GetString()!;

        using var sellerClient = _factory.CreateClient();
        sellerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var key = $"http-key-{Guid.NewGuid():N}";
        sellerClient.DefaultRequestHeaders.Add("Idempotency-Key", key);

        var payload = new CreateProductRequest(null, "HTTP Idempotent", "Desc", 20m, "HTTP-IDEMP-1", 5, null);
        var first = await sellerClient.PostAsJsonAsync("/api/products", payload);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        using var firstJson = JsonDocument.Parse(await first.Content.ReadAsStringAsync());
        Assert.True(firstJson.RootElement.GetProperty("success").GetBoolean());
        var firstId = firstJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();

        var replay = await sellerClient.PostAsJsonAsync("/api/products", payload);
        Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
        using var replayJson = JsonDocument.Parse(await replay.Content.ReadAsStringAsync());
        Assert.True(replayJson.RootElement.GetProperty("success").GetBoolean());
        Assert.Equal(firstId, replayJson.RootElement.GetProperty("data").GetProperty("id").GetGuid());

        var conflict = await sellerClient.PostAsJsonAsync("/api/products", payload with { Price = 99m });
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        using var conflictJson = JsonDocument.Parse(await conflict.Content.ReadAsStringAsync());
        Assert.False(conflictJson.RootElement.GetProperty("success").GetBoolean());
        Assert.Equal("Idempotency-Key was already used with a different request", conflictJson.RootElement.GetProperty("message").GetString());
    }

    private async Task<Products> AddProductAsync(string sku, string name, bool active = true, bool deleted = false)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        var product = new Products
        {
            Id = Guid.NewGuid(), Name = name, Sku = sku, Price = 10m, StockQty = 1,
            IsActive = active, DeletedAt = deleted ? DateTime.UtcNow : null,
            CreatedAt = DateTime.UtcNow
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product;
    }
}
