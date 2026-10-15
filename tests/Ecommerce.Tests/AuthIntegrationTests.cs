using System.Net;
using System.Net.Http.Json;
using Ecommerce.Application.Models.Requests;
using Ecommerce.Application.Models.Responses;
using Ecommerce.Common.Responses;
using Xunit;

namespace Ecommerce.Tests;

public class AuthIntegrationTests : IClassFixture<CustomWebApplicationFactory>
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

        var result = await loginResponse.Content.ReadFromJsonAsync<BaseResponse<AuthResponse>>();
        Assert.NotNull(result);
        Assert.NotNull(result.data);
        Assert.NotEmpty(result.data.token);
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
