using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ecommerce.Application.Common.Payment;
using Ecommerce.Application.Models.Requests;
using Ecommerce.Application.Payments;
using Ecommerce.Domain.Commons.Enums;
using Ecommerce.Domain.Entities.Product;
using Ecommerce.Domain.Entities.Transactions;
using Ecommerce.Domain.Entities.User;
using Ecommerce.Persistence;
using Ecommerce.Persistence.Payment;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ecommerce.Tests;

public sealed class PaymentIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public PaymentIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task InitiatePayment_ValidPendingOrder_ReturnsSnapTokenAndRedirectUrl()
    {
        var (customerClient, customerId) = await CreateAuthenticatedClientAsync("CUSTOMER");
        var (order, _) = await CreateTestOrderAsync(customerId, STATUS.PENDING, 150000m);

        var request = new InitiatePaymentRequest("midtrans");
        var response = await customerClient.PostAsJsonAsync($"/api/orders/{order.Id}/payments", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.GetProperty("success").GetBoolean());

        var data = json.RootElement.GetProperty("data");
        Assert.Equal(order.Id, data.GetProperty("orderId").GetGuid());
        Assert.False(string.IsNullOrWhiteSpace(data.GetProperty("snapToken").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(data.GetProperty("redirectUrl").GetString()));
        Assert.Equal("PENDING", data.GetProperty("status").GetString());
    }

    [Fact]
    public async Task InitiatePayment_NonPendingOrder_ReturnsBadRequest()
    {
        var (customerClient, customerId) = await CreateAuthenticatedClientAsync("CUSTOMER");
        var (order, _) = await CreateTestOrderAsync(customerId, STATUS.CANCELLED, 100000m);

        var response = await customerClient.PostAsJsonAsync($"/api/orders/{order.Id}/payments", new InitiatePaymentRequest("midtrans"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.False(json.RootElement.GetProperty("success").GetBoolean());
    }

    [Fact]
    public async Task InitiatePayment_DifferentUserOrder_ReturnsForbidden()
    {
        var (customerClient, _) = await CreateAuthenticatedClientAsync("CUSTOMER");
        var (_, otherUserId) = await CreateAuthenticatedClientAsync("CUSTOMER");
        var (order, _) = await CreateTestOrderAsync(otherUserId, STATUS.PENDING, 75000m);

        var response = await customerClient.PostAsJsonAsync($"/api/orders/{order.Id}/payments", new InitiatePaymentRequest("midtrans"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.False(json.RootElement.GetProperty("success").GetBoolean());
    }

    [Fact]
    public async Task MidtransWebhook_SettlementStatus_MarksOrderAsPaid_Idempotently()
    {
        var (_, customerId) = await CreateAuthenticatedClientAsync("CUSTOMER");
        var (order, _) = await CreateTestOrderAsync(customerId, STATUS.PENDING, 200000m);

        var gateway = _factory.Services.GetRequiredService<IPaymentGateway>() as InMemoryPaymentGateway;
        Assert.NotNull(gateway);

        var grossAmount = "200000.00";
        var signature = gateway.GenerateValidSignature(order.Id.ToString(), "200", grossAmount);

        var webhookPayload = new MidtransNotificationDto(
            OrderId: order.Id.ToString(),
            StatusCode: "200",
            GrossAmount: grossAmount,
            SignatureKey: signature,
            TransactionStatus: "settlement",
            TransactionId: $"trx-{Guid.NewGuid():N}",
            PaymentType: "bank_transfer"
        );

        // First call
        var response1 = await _client.PostAsJsonAsync("/api/payments/webhook", webhookPayload);
        Assert.Equal(HttpStatusCode.OK, response1.StatusCode);

        // Check DB state
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
            var updatedOrder = await db.Orders.FirstAsync(o => o.Id == order.Id);
            Assert.Equal(STATUS.PAID.ToString(), updatedOrder.Status);

            var payment = await db.Payments.FirstAsync(p => p.OrderId == order.Id);
            Assert.Equal(STATUS.PAID.ToString(), payment.Status);
            Assert.NotNull(payment.PaidAt);
            Assert.Equal(webhookPayload.TransactionId, payment.TransactionRef);
        }

        // Duplicate webhook call (Idempotency check)
        var response2 = await _client.PostAsJsonAsync("/api/payments/webhook", webhookPayload);
        Assert.Equal(HttpStatusCode.OK, response2.StatusCode);
    }

    [Fact]
    public async Task MidtransWebhook_InvalidSignature_ReturnsUnauthorized()
    {
        var (_, customerId) = await CreateAuthenticatedClientAsync("CUSTOMER");
        var (order, _) = await CreateTestOrderAsync(customerId, STATUS.PENDING, 100000m);

        var webhookPayload = new MidtransNotificationDto(
            OrderId: order.Id.ToString(),
            StatusCode: "200",
            GrossAmount: "100000.00",
            SignatureKey: "invalid-signature-key-12345",
            TransactionStatus: "settlement",
            TransactionId: "trx-fake"
        );

        var response = await _client.PostAsJsonAsync("/api/payments/webhook", webhookPayload);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task MidtransWebhook_CancelOrExpireStatus_CancelsOrderAndRestoresStock()
    {
        var (_, customerId) = await CreateAuthenticatedClientAsync("CUSTOMER");
        var (order, product) = await CreateTestOrderAsync(customerId, STATUS.PENDING, 50000m, itemQty: 3);

        var initialStock = product.StockQty;

        var gateway = _factory.Services.GetRequiredService<IPaymentGateway>() as InMemoryPaymentGateway;
        Assert.NotNull(gateway);

        var grossAmount = "50000.00";
        var signature = gateway.GenerateValidSignature(order.Id.ToString(), "200", grossAmount);

        var webhookPayload = new MidtransNotificationDto(
            OrderId: order.Id.ToString(),
            StatusCode: "200",
            GrossAmount: grossAmount,
            SignatureKey: signature,
            TransactionStatus: "cancel",
            TransactionId: $"trx-{Guid.NewGuid():N}"
        );

        var response = await _client.PostAsJsonAsync("/api/payments/webhook", webhookPayload);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        var updatedOrder = await db.Orders.FirstAsync(o => o.Id == order.Id);
        Assert.Equal(STATUS.CANCELLED.ToString(), updatedOrder.Status);

        var updatedProduct = await db.Products.FirstAsync(p => p.Id == product.Id);
        Assert.Equal(initialStock + 3, updatedProduct.StockQty);
    }

    private async Task<(HttpClient Client, Guid UserId)> CreateAuthenticatedClientAsync(string roleName)
    {
        var email = $"user-{Guid.NewGuid():N}@example.com";
        await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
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
            if (roleName != "CUSTOMER")
            {
                var role = db.Roles.FirstOrDefault(r => r.Name == roleName) ?? new Roles { Id = Guid.NewGuid(), Name = roleName };
                if (!db.Roles.Any(r => r.Name == roleName)) db.Roles.Add(role);
                db.UserRoles.Add(new UserRoles { UserId = user.Id, RoleId = role.Id });
                await db.SaveChangesAsync();
            }
        }

        var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest { email = email, password = "SecurePassword123!" });
        using var loginJson = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var token = loginJson.RootElement.GetProperty("data").GetProperty("tokens").GetProperty("accessToken").GetString()!;

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (client, userId);
    }

    private async Task<(Orders Order, Products Product)> CreateTestOrderAsync(
        Guid userId,
        STATUS orderStatus,
        decimal totalAmount,
        int itemQty = 2)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();

        var product = new Products
        {
            Id = Guid.NewGuid(),
            Name = $"Test Product {Guid.NewGuid():N}",
            Sku = $"SKU-{Guid.NewGuid():N}"[..12],
            Price = totalAmount / itemQty,
            StockQty = 10,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        db.Products.Add(product);

        var order = new Orders
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TotalAmount = totalAmount,
            Status = orderStatus.ToString(),
            CreatedAt = DateTime.UtcNow
        };
        db.Orders.Add(order);

        var orderItem = new OrderItems
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            ProductId = product.Id,
            Quantity = itemQty,
            UnitPrice = product.Price
        };
        db.OrderItems.Add(orderItem);

        await db.SaveChangesAsync();
        return (order, product);
    }
}
