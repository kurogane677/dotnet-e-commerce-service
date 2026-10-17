using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ecommerce.Application.Models.Requests;
using Xunit;
namespace Ecommerce.Tests;
public partial class AuthIntegrationTests
{
    [Fact] public async Task Membership_WithoutToken_ShouldReturnUnauthorized() { var response = await _client.GetAsync("/api/me/membership"); Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode); }
    [Fact] public async Task Membership_WithoutTier_ShouldReturnNotFoundOrNoContent() { var email = $"member-{Guid.NewGuid():N}@example.com"; var username = $"m{Guid.NewGuid():N}"[..15]; await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { fullName = "Member", username = username, email = email, password = "SecurePassword123!" }); var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest { email = email, password = "SecurePassword123!" }); using var json = JsonDocument.Parse(await login.Content.ReadAsStringAsync()); var token = json.RootElement.GetProperty("data").GetProperty("tokens").GetProperty("accessToken").GetString()!; _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token); var response = await _client.GetAsync("/api/me/membership"); _client.DefaultRequestHeaders.Authorization = null; Assert.True(response.StatusCode is HttpStatusCode.NoContent or HttpStatusCode.NotFound); }
}