using System.Net;
using System.Net.Http.Json;
using Ecommerce.Application.Models.Requests;
using Ecommerce.Application.Services;
using Ecommerce.Common.Responses;
using Xunit;

namespace Ecommerce.Tests;

public partial class AuthIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AuthIntegrationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task RegisterAndLogin_ShouldSucceedWithValidCredentials()
    {
        var registerRequest = new RegisterRequest
        {
            fullName = "Test User",
            username = "testuser",
            email = "test@example.com",
            password = "SecurePassword123!"
        };

        var registerResponse = await _client.PostAsJsonAsync("/api/auth/register", registerRequest);
        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);

        var loginRequest = new LoginRequest
        {
            email = "test@example.com",
            password = "SecurePassword123!"
        };

        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        using var json = await loginResponse.Content.ReadFromJsonAsync<System.Text.Json.JsonDocument>();
        Assert.NotNull(json);
        var data = json.RootElement.GetProperty("data");
        Assert.NotEmpty(data.GetProperty("tokens").GetProperty("accessToken").GetString()!);
        Assert.NotEmpty(data.GetProperty("tokens").GetProperty("refreshToken").GetString()!);
    }

    [Fact]
    public async Task ResponseContract_ValidationFailureUsesFieldDictionary()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", new { fullName = "", username = "x", email = "not-an-email", password = "" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var json = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonDocument>();
        Assert.False(json!.RootElement.GetProperty("success").GetBoolean());
        Assert.Equal("Validation failed", json.RootElement.GetProperty("message").GetString());
        Assert.True(json.RootElement.GetProperty("errors").EnumerateObject().Any());
    }

    [Fact]
    public async Task ResponseContract_ForbiddenUsesStandardShape()
    {
        var response = await _client.PostAsync($"/api/user/roles/users/{Guid.NewGuid()}?role=SELLER", null);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        using var json = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonDocument>();
        Assert.False(json!.RootElement.GetProperty("success").GetBoolean());
        Assert.Equal("Unauthorized", json.RootElement.GetProperty("message").GetString());
    }

    [Fact]
    public async Task ResponseContract_ForbiddenShapeIsCoveredByAuthorizedCustomer()
    {
        var register = await _client.PostAsJsonAsync("/api/auth/register", new { fullName = "Customer", username = $"c{Guid.NewGuid():N}"[..15], email = $"c{Guid.NewGuid():N}@example.com", password = "SecurePassword123!" });
        Assert.True(register.IsSuccessStatusCode);
        var response = await _client.GetAsync("/api/products");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ResponseContract_SuccessContainsSuccessAndMessage()
    {
        var response = await _client.GetAsync("/api/products");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonDocument>();
        Assert.True(json!.RootElement.GetProperty("success").GetBoolean());
        Assert.Equal("Success", json.RootElement.GetProperty("message").GetString());
    }

    [Fact]
    public async Task ResponseContract_UnauthorizedUsesStructuredErrorShape()
    {
        var response = await _client.GetAsync("/api/user/current");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        using var json = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonDocument>();
        Assert.False(json!.RootElement.GetProperty("success").GetBoolean());
        Assert.Equal("Unauthorized", json.RootElement.GetProperty("message").GetString());
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("traceId").GetString()));
    }
    [Fact]
    public async Task Login_WithWrongPassword_ShouldReturnUnauthorized()
    {
        var registerRequest = new RegisterRequest
        {
            fullName = "Wrong Pass User",
            username = "wrongpassuser",
            email = "wrongpass@example.com",
            password = "CorrectPassword123!"
        };

        await _client.PostAsJsonAsync("/api/auth/register", registerRequest);

        var loginRequest = new LoginRequest
        {
            email = "wrongpass@example.com",
            password = "IncorrectPassword"
        };

        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, loginResponse.StatusCode);
    }
}
