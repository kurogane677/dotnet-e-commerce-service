using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ecommerce.Application.Models.Requests;
using Ecommerce.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Ecommerce.Tests;

public partial class AuthIntegrationTests
{
    [Fact]
    public async Task Refresh_ShouldRotateToken_AndRejectReuse()
    {
        var email = $"rotate-{Guid.NewGuid():N}@example.com";
        await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { fullName = "Rotate User", username = $"rotate-{Guid.NewGuid():N}", email = email, password = "SecurePassword123!" });
        var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest { email = email, password = "SecurePassword123!" });
        using var loginJson = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var first = loginJson.RootElement.GetProperty("data").GetProperty("tokens");
        var firstRefresh = first.GetProperty("refreshToken").GetString()!;

        var refresh = await _client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = firstRefresh });
        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
        using var refreshJson = JsonDocument.Parse(await refresh.Content.ReadAsStringAsync());
        var secondRefresh = refreshJson.RootElement.GetProperty("data").GetProperty("tokens").GetProperty("refreshToken").GetString()!;
        Assert.NotEqual(firstRefresh, secondRefresh);

        var reuse = await _client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = firstRefresh });
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
    }

    [Fact]
    public async Task LogoutAll_ShouldRevokeAuthenticatedUsersSessions()
    {
        var email = $"logout-all-{Guid.NewGuid():N}@example.com";
        await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { fullName = "Logout User", username = $"logout-{Guid.NewGuid():N}", email = email, password = "SecurePassword123!" });
        var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest { email = email, password = "SecurePassword123!" });
        using var loginJson = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var tokens = loginJson.RootElement.GetProperty("data").GetProperty("tokens");
        var access = tokens.GetProperty("accessToken").GetString()!;
        var refreshToken = tokens.GetProperty("refreshToken").GetString()!;

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", access);
        var logout = await _client.PostAsync("/api/auth/logout-all", null);
        _client.DefaultRequestHeaders.Authorization = null;
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var refresh = await _client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }
}