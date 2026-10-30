using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ecommerce.Application.Order;
using Ecommerce.Common.Responses;
using Ecommerce.Domain.Entities.Product;
using Ecommerce.Domain.Entities.Transactions;
using Ecommerce.Domain.Entities.User;
using Ecommerce.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Ecommerce.Tests;

public class OrderIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public OrderIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private async Task<(HttpClient Client, Guid UserId)> CreateAuthenticatedClientAsync(string roleName = "BUYER")
    {
        var email = $"order-{Guid.NewGuid():N}@example.com";
        await _client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = $"{roleName} User",
            username = $"u{Guid.NewGuid():N}"[..15],
            email = email,
            password = "SecurePassword123!"
        });

        Guid userId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
            var user = db.Users.First(u => u.Email == email);
            userId = user.Id;
            var role = db.Roles.FirstOrDefault(r => r.Name == roleName) ?? new Roles { Id = Guid.NewGuid(), Name = roleName };
            if (!db.Roles.Any(r => r.Name == roleName)) db.Roles.Add(role);
            db.UserRoles.Add(new UserRoles { UserId = user.Id, RoleId = role.Id });
            await db.SaveChangesAsync();
        }

        var login = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            email = email,
            password = "SecurePassword123!"
        });
        using var loginJson = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var token = loginJson.RootElement.GetProperty("data").GetProperty("tokens").GetProperty("accessToken").GetString()!;

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (client, userId);
    }

    private async Task<Orders> SeedOrderAsync(Guid userId, string status = "PENDING", decimal amount = 50000m)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();

        var product = new Products
        {
            Id = Guid.NewGuid(),
            Name = $"Order Test Product {Guid.NewGuid():N}",
            Sku = $"SKU-{Guid.NewGuid():N}"[..12],
            Price = amount,
            StockQty = 10,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        db.Products.Add(product);

        var address = new Addresses
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Label = "Rumah",
            Line1 = "Jl. Jenderal Sudirman No. 1",
            City = "Jakarta",
            PostalCode = "10220",
            Country = "Indonesia",
            CreatedAt = DateTime.UtcNow
        };
        db.Addresses.Add(address);

        var order = new Orders
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ShippingAddressId = address.Id,
            ShippingAddress = address,
            Status = status,
            TotalAmount = amount,
            CreatedAt = DateTime.UtcNow,
            Items = new List<OrderItems>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    ProductId = product.Id,
                    Product = product,
                    Quantity = 1,
                    UnitPrice = amount
                }
            },
            Payments = new List<Payments>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    Method = "midtrans",
                    Amount = amount,
                    Status = status == "PAID" ? "SETTLEMENT" : "PENDING",
                    TransactionRef = $"TRX-{Guid.NewGuid():N}"[..15],
                    PaidAt = status == "PAID" ? DateTime.UtcNow : null
                }
            }
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync();
        return order;
    }

    [Fact]
    public async Task GetOrders_Unauthorized_Returns401()
    {
        var response = await _client.GetAsync("/api/orders");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetUserOrders_ReturnsOnlyCurrentUserOrders()
    {
        var (client1, user1Id) = await CreateAuthenticatedClientAsync("BUYER");
        var (_, user2Id) = await CreateAuthenticatedClientAsync("BUYER");

        var order1 = await SeedOrderAsync(user1Id, "PENDING", 25000m);
        var order2 = await SeedOrderAsync(user2Id, "PENDING", 40000m);

        var response = await client1.GetAsync("/api/orders");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<BaseResponse<List<OrderResponse>>>();
        var orders = result?.data;
        Assert.NotNull(orders);
        Assert.Contains(orders, o => o.Id == order1.Id);
        Assert.DoesNotContain(orders, o => o.Id == order2.Id);

        var returnedOrder = orders.First(o => o.Id == order1.Id);
        Assert.Single(returnedOrder.Items);
        Assert.Equal(25000m, returnedOrder.TotalAmount);
        Assert.NotNull(returnedOrder.ShippingAddress);
        Assert.Equal("Jakarta", returnedOrder.ShippingAddress.City);
        Assert.Single(returnedOrder.Payments);
    }

    [Fact]
    public async Task GetUserOrders_WithStatusFilter_ReturnsFilteredOrders()
    {
        var (client, userId) = await CreateAuthenticatedClientAsync("BUYER");

        var pendingOrder = await SeedOrderAsync(userId, "PENDING", 15000m);
        var paidOrder = await SeedOrderAsync(userId, "PAID", 30000m);

        var response = await client.GetAsync("/api/orders?status=PAID");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<BaseResponse<List<OrderResponse>>>();
        var orders = result?.data;
        Assert.NotNull(orders);
        Assert.Contains(orders, o => o.Id == paidOrder.Id);
        Assert.DoesNotContain(orders, o => o.Id == pendingOrder.Id);
    }

    [Fact]
    public async Task GetOrderById_OwnerCanAccess()
    {
        var (client, userId) = await CreateAuthenticatedClientAsync("BUYER");
        var order = await SeedOrderAsync(userId, "PENDING", 20000m);

        var response = await client.GetAsync($"/api/orders/{order.Id}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<BaseResponse<OrderResponse>>();
        var orderRes = result?.data;
        Assert.NotNull(orderRes);
        Assert.Equal(order.Id, orderRes.Id);
        Assert.Equal("PENDING", orderRes.Status);
    }

    [Fact]
    public async Task GetOrderById_OtherUser_Returns403Forbidden()
    {
        var (client1, user1Id) = await CreateAuthenticatedClientAsync("BUYER");
        var (client2, _) = await CreateAuthenticatedClientAsync("BUYER");

        var order1 = await SeedOrderAsync(user1Id, "PENDING", 20000m);

        var response = await client2.GetAsync($"/api/orders/{order1.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetOrderById_Admin_CanAccessAnyOrder()
    {
        var (_, user1Id) = await CreateAuthenticatedClientAsync("BUYER");
        var (adminClient, _) = await CreateAuthenticatedClientAsync("ADMIN");

        var order1 = await SeedOrderAsync(user1Id, "PENDING", 20000m);

        var response = await adminClient.GetAsync($"/api/orders/{order1.Id}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<BaseResponse<OrderResponse>>();
        var orderRes = result?.data;
        Assert.NotNull(orderRes);
        Assert.Equal(order1.Id, orderRes.Id);
    }

    [Fact]
    public async Task GetOrderById_NotFound_Returns404()
    {
        var (client, _) = await CreateAuthenticatedClientAsync("BUYER");
        var response = await client.GetAsync($"/api/orders/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetAllOrders_NonAdmin_Returns403Forbidden()
    {
        var (buyerClient, _) = await CreateAuthenticatedClientAsync("BUYER");
        var response = await buyerClient.GetAsync("/api/orders/all");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetAllOrders_Admin_ReturnsAllOrders()
    {
        var (_, user1Id) = await CreateAuthenticatedClientAsync("BUYER");
        var (_, user2Id) = await CreateAuthenticatedClientAsync("BUYER");
        var (adminClient, _) = await CreateAuthenticatedClientAsync("ADMIN");

        var order1 = await SeedOrderAsync(user1Id, "PENDING", 10000m);
        var order2 = await SeedOrderAsync(user2Id, "COMPLETED", 20000m);

        var response = await adminClient.GetAsync("/api/orders/all");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<BaseResponse<List<OrderResponse>>>();
        var orders = result?.data;
        Assert.NotNull(orders);
        Assert.Contains(orders, o => o.Id == order1.Id);
        Assert.Contains(orders, o => o.Id == order2.Id);
    }

    [Fact]
    public async Task GetAllOrders_Admin_WithStatusFilter_ReturnsFiltered()
    {
        var (_, user1Id) = await CreateAuthenticatedClientAsync("BUYER");
        var (adminClient, _) = await CreateAuthenticatedClientAsync("ADMIN");

        var pendingOrder = await SeedOrderAsync(user1Id, "PENDING", 12000m);
        var cancelledOrder = await SeedOrderAsync(user1Id, "CANCELLED", 18000m);

        var response = await adminClient.GetAsync("/api/orders/all?status=CANCELLED");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<BaseResponse<List<OrderResponse>>>();
        var orders = result?.data;
        Assert.NotNull(orders);
        Assert.Contains(orders, o => o.Id == cancelledOrder.Id);
        Assert.DoesNotContain(orders, o => o.Id == pendingOrder.Id);
    }

    [Fact]
    public async Task CancelOrder_OwnerPending_ReturnsOkAndRestoresStock()
    {
        var (buyerClient, userId) = await CreateAuthenticatedClientAsync("BUYER");
        var order = await SeedOrderAsync(userId, "PENDING", 25000m);
        var productId = order.Items.First().ProductId;

        using var scopeBefore = _factory.Services.CreateScope();
        var dbBefore = scopeBefore.ServiceProvider.GetRequiredService<EcommerceDbContext>();
        var productBefore = await dbBefore.Products.FindAsync(productId);
        Assert.NotNull(productBefore);
        var initialStock = productBefore.StockQty;

        var response = await buyerClient.PostAsync($"/api/orders/{order.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var scopeAfter = _factory.Services.CreateScope();
        var dbAfter = scopeAfter.ServiceProvider.GetRequiredService<EcommerceDbContext>();
        var cancelledOrder = await dbAfter.Orders.FindAsync(order.Id);
        Assert.NotNull(cancelledOrder);
        Assert.Equal("CANCELLED", cancelledOrder.Status);

        var productAfter = await dbAfter.Products.FindAsync(productId);
        Assert.NotNull(productAfter);
        Assert.Equal(initialStock + 1, productAfter.StockQty);
    }

    [Fact]
    public async Task CancelOrder_OtherUser_ReturnsForbidden()
    {
        var (_, ownerId) = await CreateAuthenticatedClientAsync("BUYER");
        var (otherBuyerClient, _) = await CreateAuthenticatedClientAsync("BUYER");
        var order = await SeedOrderAsync(ownerId, "PENDING", 25000m);

        var response = await otherBuyerClient.PostAsync($"/api/orders/{order.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CancelOrder_NonPendingOrder_ReturnsConflict()
    {
        var (buyerClient, userId) = await CreateAuthenticatedClientAsync("BUYER");
        var order = await SeedOrderAsync(userId, "COMPLETED", 25000m);

        var response = await buyerClient.PostAsync($"/api/orders/{order.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CancelOrder_Admin_CanCancelAnyPendingOrder()
    {
        var (_, userId) = await CreateAuthenticatedClientAsync("BUYER");
        var (adminClient, _) = await CreateAuthenticatedClientAsync("ADMIN");
        var order = await SeedOrderAsync(userId, "PENDING", 30000m);

        var response = await adminClient.PostAsync($"/api/orders/{order.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EcommerceDbContext>();
        var cancelled = await db.Orders.FindAsync(order.Id);
        Assert.NotNull(cancelled);
        Assert.Equal("CANCELLED", cancelled.Status);
    }

    [Fact]
    public async Task CancelExpiredOrders_ViaService_CancelsAndRestoresStock()
    {
        var (_, userId) = await CreateAuthenticatedClientAsync("BUYER");
        var order = await SeedOrderAsync(userId, "PENDING", 15000m);
        var productId = order.Items.First().ProductId;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EcommerceDbContext>();
            var seeded = await db.Orders.FindAsync(order.Id);
            Assert.NotNull(seeded);
            seeded.CreatedAt = DateTime.UtcNow.AddHours(-25);
            await db.SaveChangesAsync();
        }

        using (var scope = _factory.Services.CreateScope())
        {
            var orderService = scope.ServiceProvider.GetRequiredService<Ecommerce.Application.Order.IOrderService>();
            var cancelledCount = await orderService.CancelExpiredOrdersAsync(TimeSpan.FromHours(24), 50);
            Assert.True(cancelledCount >= 1);

            var db = scope.ServiceProvider.GetRequiredService<EcommerceDbContext>();
            var updated = await db.Orders.FindAsync(order.Id);
            Assert.NotNull(updated);
            Assert.Equal("CANCELLED", updated.Status);

            var product = await db.Products.FindAsync(productId);
            Assert.NotNull(product);
            Assert.Equal(11, product.StockQty);
        }
    }
}
