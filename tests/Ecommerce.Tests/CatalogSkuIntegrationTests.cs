using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Ecommerce.Application.Catalog;
using Ecommerce.Domain.Entities.Product;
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
