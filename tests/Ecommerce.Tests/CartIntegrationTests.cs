using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ecommerce.Application.Cart;
using Ecommerce.Application.Models.Requests;
using Ecommerce.Domain.Entities.Product;
using Ecommerce.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Ecommerce.Tests;

public sealed class CartIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public CartIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private async Task<(HttpClient client, Guid userId)> CreateAuthenticatedUserAsync(string prefix)
    {
        var client = _factory.CreateClient();
        var email = $"{prefix}-{Guid.NewGuid():N}@example.com";
        var username = $"{prefix}{Guid.NewGuid():N}"[..15];
        var register = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            fullName = $"{prefix} User",
            username = username,
            email = email,
            password = "SecurePassword123!"
        });
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);

        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            email = email,
            password = "SecurePassword123!"
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        using var json = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var token = json.RootElement.GetProperty("data").GetProperty("tokens").GetProperty("accessToken").GetString()!;

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (client, Guid.Empty);
    }

    private async Task<Products> SeedProductAsync(string name, decimal price, int stock, bool isActive = true, bool softDeleted = false)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        var product = new Products
        {
            Id = Guid.NewGuid(),
            Name = name,
            Price = price,
            StockQty = stock,
            Sku = $"SKU-{Guid.NewGuid():N}"[..12],
            IsActive = isActive,
            DeletedAt = softDeleted ? DateTime.UtcNow : null
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product;
    }

    [Fact]
    public async Task Cart_WithoutToken_ReturnsUnauthorized()
    {
        var unauthedClient = _factory.CreateClient();
        var response = await unauthedClient.GetAsync("/api/cart");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Cart_AddAccumulateAndSummary_CalculatesCorrectly()
    {
        var (client, _) = await CreateAuthenticatedUserAsync("cartuser1");
        var product1 = await SeedProductAsync("Keyboard Mechanical", 100_000m, 10);
        var product2 = await SeedProductAsync("Gaming Mouse", 50_000m, 5);

        // Add product 1 with qty 2
        var addRes1 = await client.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(product1.Id, 2));
        Assert.Equal(HttpStatusCode.OK, addRes1.StatusCode);

        // Add product 1 again with qty 3 (accumulates to 5)
        var addRes2 = await client.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(product1.Id, 3));
        Assert.Equal(HttpStatusCode.OK, addRes2.StatusCode);

        // Add product 2 with qty 1
        var addRes3 = await client.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(product2.Id, 1));
        Assert.Equal(HttpStatusCode.OK, addRes3.StatusCode);

        // Get Cart Summary
        var getRes = await client.GetAsync("/api/cart");
        Assert.Equal(HttpStatusCode.OK, getRes.StatusCode);

        using var json = JsonDocument.Parse(await getRes.Content.ReadAsStringAsync());
        var data = json.RootElement.GetProperty("data");
        Assert.Equal(6, data.GetProperty("totalQuantity").GetInt32());
        Assert.Equal(550_000m, data.GetProperty("totalAmount").GetDecimal());

        var items = data.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(2, items.Count);
    }

    [Fact]
    public async Task Cart_UpdateQuantityAndDeletesWhenZeroOrNegative()
    {
        var (client, _) = await CreateAuthenticatedUserAsync("cartuser2");
        var product = await SeedProductAsync("Monitor 24 inch", 1_500_000m, 10);

        var addRes = await client.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(product.Id, 2));
        using var addJson = JsonDocument.Parse(await addRes.Content.ReadAsStringAsync());
        var itemId = addJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();

        // Update quantity to 4
        var updateRes = await client.PutAsJsonAsync($"/api/cart/items/{itemId}", new UpdateCartItemRequest(4));
        Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);
        using var updateJson = JsonDocument.Parse(await updateRes.Content.ReadAsStringAsync());
        Assert.Equal(4, updateJson.RootElement.GetProperty("data").GetProperty("totalQuantity").GetInt32());

        // Update quantity to 0 (should remove item)
        var updateZeroRes = await client.PutAsJsonAsync($"/api/cart/items/{itemId}", new UpdateCartItemRequest(0));
        Assert.Equal(HttpStatusCode.OK, updateZeroRes.StatusCode);
        using var zeroJson = JsonDocument.Parse(await updateZeroRes.Content.ReadAsStringAsync());
        Assert.Equal(0, zeroJson.RootElement.GetProperty("data").GetProperty("totalQuantity").GetInt32());
        Assert.Empty(zeroJson.RootElement.GetProperty("data").GetProperty("items").EnumerateArray().ToList());
    }

    [Fact]
    public async Task Cart_RemoveSingleItemAndClearCart_WorksCorrectly()
    {
        var (client, _) = await CreateAuthenticatedUserAsync("cartuser3");
        var product1 = await SeedProductAsync("Item A", 10_000m, 10);
        var product2 = await SeedProductAsync("Item B", 20_000m, 10);

        var add1 = await client.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(product1.Id, 1));
        var add2 = await client.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(product2.Id, 1));
        using var add1Json = JsonDocument.Parse(await add1.Content.ReadAsStringAsync());
        var item1Id = add1Json.RootElement.GetProperty("data").GetProperty("id").GetGuid();

        // Delete single item
        var delSingle = await client.DeleteAsync($"/api/cart/items/{item1Id}");
        Assert.Equal(HttpStatusCode.NoContent, delSingle.StatusCode);

        // Verify 1 item remaining
        var get1 = await client.GetAsync("/api/cart");
        using var get1Json = JsonDocument.Parse(await get1.Content.ReadAsStringAsync());
        Assert.Equal(1, get1Json.RootElement.GetProperty("data").GetProperty("totalQuantity").GetInt32());

        // Clear cart
        var clear = await client.DeleteAsync("/api/cart");
        Assert.Equal(HttpStatusCode.NoContent, clear.StatusCode);

        // Verify cart is now empty
        var get2 = await client.GetAsync("/api/cart");
        using var get2Json = JsonDocument.Parse(await get2.Content.ReadAsStringAsync());
        Assert.Equal(0, get2Json.RootElement.GetProperty("data").GetProperty("totalQuantity").GetInt32());
    }

    [Fact]
    public async Task Cart_Guards_RejectsExcessStockInactiveAndSoftDeleted()
    {
        var (client, _) = await CreateAuthenticatedUserAsync("cartuser4");
        var limitedStockProduct = await SeedProductAsync("Limited Item", 10_000m, 2);
        var inactiveProduct = await SeedProductAsync("Inactive Item", 10_000m, 10, isActive: false);
        var softDeletedProduct = await SeedProductAsync("Deleted Item", 10_000m, 10, isActive: true, softDeleted: true);

        // Exceeds stock on initial add
        var resExcess = await client.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(limitedStockProduct.Id, 5));
        Assert.Equal(HttpStatusCode.BadRequest, resExcess.StatusCode);

        // Add valid qty
        var resOk = await client.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(limitedStockProduct.Id, 2));
        Assert.Equal(HttpStatusCode.OK, resOk.StatusCode);

        // Accumulate exceeds stock
        var resAccumulateExcess = await client.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(limitedStockProduct.Id, 1));
        Assert.Equal(HttpStatusCode.BadRequest, resAccumulateExcess.StatusCode);

        // Inactive product
        var resInactive = await client.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(inactiveProduct.Id, 1));
        Assert.Equal(HttpStatusCode.BadRequest, resInactive.StatusCode);

        // Soft deleted product
        var resDeleted = await client.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(softDeletedProduct.Id, 1));
        Assert.Equal(HttpStatusCode.BadRequest, resDeleted.StatusCode);
    }

    [Fact]
    public async Task Cart_OwnershipIsolation_UserCannotMutateOrDeleteOtherUsersCartItem()
    {
        var (clientA, _) = await CreateAuthenticatedUserAsync("cartownerA");
        var (clientB, _) = await CreateAuthenticatedUserAsync("cartownerB");
        var product = await SeedProductAsync("Shared Product", 30_000m, 10);

        // User A adds product
        var addResA = await clientA.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(product.Id, 2));
        using var addJsonA = JsonDocument.Parse(await addResA.Content.ReadAsStringAsync());
        var itemAId = addJsonA.RootElement.GetProperty("data").GetProperty("id").GetGuid();

        // User B tries to update User A's item -> returns 404 (isolation)
        var updateByB = await clientB.PutAsJsonAsync($"/api/cart/items/{itemAId}", new UpdateCartItemRequest(1));
        Assert.Equal(HttpStatusCode.NotFound, updateByB.StatusCode);

        // User B tries to delete User A's item -> returns 404
        var deleteByB = await clientB.DeleteAsync($"/api/cart/items/{itemAId}");
        Assert.Equal(HttpStatusCode.NotFound, deleteByB.StatusCode);

        // User B cart remains empty
        var cartB = await clientB.GetAsync("/api/cart");
        using var cartBJson = JsonDocument.Parse(await cartB.Content.ReadAsStringAsync());
        Assert.Equal(0, cartBJson.RootElement.GetProperty("data").GetProperty("totalQuantity").GetInt32());

        // User A cart remains intact with qty 2
        var cartA = await clientA.GetAsync("/api/cart");
        using var cartAJson = JsonDocument.Parse(await cartA.Content.ReadAsStringAsync());
        Assert.Equal(2, cartAJson.RootElement.GetProperty("data").GetProperty("totalQuantity").GetInt32());
    }

    [Fact]
    public async Task Cart_ProductWithImages_ReturnsImageUrlInCartItemResponse()
    {
        var (client, _) = await CreateAuthenticatedUserAsync("cartimguser");
        var productId = Guid.NewGuid();
        var product = new Products
        {
            Id = productId,
            Name = "Product With Image",
            Price = 150_000m,
            StockQty = 10,
            Sku = $"SKU-{Guid.NewGuid():N}"[..12],
            IsActive = true,
            Images = new List<ProductImages>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    ProductId = productId,
                    Url = "https://images.example.com/secondary.png",
                    IsPrimary = false,
                    SortOrder = 2
                },
                new()
                {
                    Id = Guid.NewGuid(),
                    ProductId = productId,
                    Url = "https://images.example.com/primary.png",
                    IsPrimary = true,
                    SortOrder = 1
                }
            }
        };

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
            db.Products.Add(product);
            await db.SaveChangesAsync();
        }

        var addRes = await client.PostAsJsonAsync("/api/cart/items", new AddCartItemRequest(product.Id, 1));
        Assert.Equal(HttpStatusCode.OK, addRes.StatusCode);
        using var addJson = JsonDocument.Parse(await addRes.Content.ReadAsStringAsync());
        var addedImageUrl = addJson.RootElement.GetProperty("data").GetProperty("imageUrl").GetString();
        Assert.Equal("https://images.example.com/primary.png", addedImageUrl);

        var getRes = await client.GetAsync("/api/cart");
        Assert.Equal(HttpStatusCode.OK, getRes.StatusCode);
        using var getJson = JsonDocument.Parse(await getRes.Content.ReadAsStringAsync());
        var items = getJson.RootElement.GetProperty("data").GetProperty("items");
        var itemImageUrl = items[0].GetProperty("imageUrl").GetString();
        Assert.Equal("https://images.example.com/primary.png", itemImageUrl);
    }
}
