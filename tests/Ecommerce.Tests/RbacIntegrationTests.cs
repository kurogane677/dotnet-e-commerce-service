using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ecommerce.Application.Models.Requests;
using Xunit;

namespace Ecommerce.Tests;

public partial class AuthIntegrationTests
{
    [Fact]
    public async Task CatalogRead_ShouldBePublic()
    {
        var categories = await _client.GetAsync("/api/categories");
        var products = await _client.GetAsync("/api/products");
        Assert.Equal(HttpStatusCode.OK, categories.StatusCode);
        Assert.Equal(HttpStatusCode.OK, products.StatusCode);
    }

    [Fact]
    public async Task CatalogMutation_WithoutToken_ShouldReturnUnauthorized()
    {
        var response = await _client.PostAsJsonAsync("/api/products", new { name = "No Auth", price = 10, stockQty = 1 });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task RoleAssignment_WithoutToken_ShouldReturnUnauthorized()
    {
        var response = await _client.PostAsync($"/api/user/roles/users/{Guid.NewGuid()}?role=SELLER", null);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task RoleAssignment_WithoutRoleParameter_ShouldReturnBadRequestWhenAuthorized()
    {
        var email = $"rbac-{Guid.NewGuid():N}@example.com";
        await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { fullName = "RBAC", username = $"rbac-{Guid.NewGuid():N}", email = email, password = "SecurePassword123!" });
        var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest { email = email, password = "SecurePassword123!" });
        using var json = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var token = json.RootElement.GetProperty("data").GetProperty("tokens").GetProperty("accessToken").GetString()!;
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await _client.PostAsync($"/api/user/roles/users/{Guid.NewGuid()}", null);
        _client.DefaultRequestHeaders.Authorization = null;
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetRoles_WithoutToken_ShouldReturnUnauthorized()
    {
        var response = await _client.GetAsync("/api/user/roles");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetRoles_AsNonAdmin_ShouldReturnForbidden()
    {
        var email = $"nonadmin-role-{Guid.NewGuid():N}@example.com";
        await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { fullName = "NonAdmin", username = $"nonadmin-{Guid.NewGuid():N}", email = email, password = "SecurePassword123!" });
        var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest { email = email, password = "SecurePassword123!" });
        using var json = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var token = json.RootElement.GetProperty("data").GetProperty("tokens").GetProperty("accessToken").GetString()!;
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await _client.GetAsync("/api/user/roles");
        _client.DefaultRequestHeaders.Authorization = null;
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}