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
    public async Task UserProfile_ShouldReadAndUpdateOwnProfile()
    {
        var email = $"profile-{Guid.NewGuid():N}@example.com"; var username = $"p{Guid.NewGuid():N}"[..15];
        await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { fullName = "Profile User", username = username, email = email, password = "SecurePassword123!" });
        var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest { email = email, password = "SecurePassword123!" });
        using var json = JsonDocument.Parse(await login.Content.ReadAsStringAsync()); var token = json.RootElement.GetProperty("data").GetProperty("tokens").GetProperty("accessToken").GetString()!;
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var update = await _client.PutAsJsonAsync("/api/user/current", new { fullName = "Updated User", username = username, email = email, avatarUrl = "https://cdn.test/avatar.png" });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var profile = await update.Content.ReadFromJsonAsync<JsonDocument>(); Assert.Equal("Updated User", profile!.RootElement.GetProperty("data").GetProperty("fullName").GetString());
        _client.DefaultRequestHeaders.Authorization = null;
    }

    [Fact]
    public async Task UserProfile_WithoutToken_ShouldReturnUnauthorized()
    {
        var response = await _client.GetAsync("/api/user/current"); Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_WithWrongCurrentPassword_ShouldReturnUnauthorized()
    {
        var email = $"password-{Guid.NewGuid():N}@example.com";
        await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { fullName = "Password User", username = $"password-{Guid.NewGuid():N}", email = email, password = "SecurePassword123!" });
        var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest { email = email, password = "SecurePassword123!" }); using var json = JsonDocument.Parse(await login.Content.ReadAsStringAsync()); var token = json.RootElement.GetProperty("data").GetProperty("tokens").GetProperty("accessToken").GetString()!;
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token); var response = await _client.PutAsJsonAsync("/api/user/current/security/password", new { currentPassword = "WrongPassword", newPassword = "NewSecurePassword123!" }); _client.DefaultRequestHeaders.Authorization = null;
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}