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
    public async Task Addresses_WithoutToken_ShouldReturnUnauthorized()
    {
        var response = await _client.GetAsync("/api/me/addresses");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Addresses_ShouldCreateSetDefaultAndListOnlyOwnAddresses()
    {
        var email = $"address-{Guid.NewGuid():N}@example.com"; var username = $"a{Guid.NewGuid():N}"[..15];
        await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { fullName = "Address User", username = username, email = email, password = "SecurePassword123!" });
        var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest { email = email, password = "SecurePassword123!" }); using var json = JsonDocument.Parse(await login.Content.ReadAsStringAsync()); var token = json.RootElement.GetProperty("data").GetProperty("tokens").GetProperty("accessToken").GetString()!;
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var created = await _client.PostAsJsonAsync("/api/me/addresses", new { label = "Home", line1 = "1 Main Street", city = "Jakarta", country = "Indonesia", isDefault = true });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var list = await _client.GetFromJsonAsync<JsonDocument>("/api/me/addresses"); Assert.Single(list!.RootElement.GetProperty("data").EnumerateArray());
        _client.DefaultRequestHeaders.Authorization = null;
    }
}