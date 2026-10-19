using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ecommerce.Application.Models.Requests;
using Xunit;
namespace Ecommerce.Tests;
public partial class AuthIntegrationTests
{
    private async Task<HttpClient> AddressClientAsync()
    {
        var email = $"address-{Guid.NewGuid():N}@example.com"; var username = $"a{Guid.NewGuid():N}"[..15];
        await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { fullName = "Address User", username = username, email = email, password = "SecurePassword123!" });
        var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest { email = email, password = "SecurePassword123!" }); using var json = JsonDocument.Parse(await login.Content.ReadAsStringAsync()); var token = json.RootElement.GetProperty("data").GetProperty("tokens").GetProperty("accessToken").GetString()!;
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token); return _client;
    }
    [Fact] public async Task Addresses_WithoutToken_ShouldReturnUnauthorized() { var response = await _client.GetAsync("/api/user/address"); Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode); }
    [Fact] public async Task AddressSpecific_WithoutToken_ShouldReturnUnauthorized() { var response = await _client.GetAsync($"/api/user/address/{Guid.NewGuid()}"); Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode); }
    [Fact] public async Task Addresses_ShouldCreateUpdateDefaultAndDelete()
    {
        var client = await AddressClientAsync(); var first = await client.PostAsJsonAsync("/api/user/address", new { label = "Home", line1 = "1 Main Street", city = "Jakarta", country = "Indonesia", isDefault = true }); Assert.True(first.StatusCode == HttpStatusCode.OK, $"{first.StatusCode}: {await first.Content.ReadAsStringAsync()}"); using var firstJson = JsonDocument.Parse(await first.Content.ReadAsStringAsync()); var firstId = firstJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        var second = await client.PostAsJsonAsync("/api/user/address", new { label = "Office", line1 = "2 Office Road", city = "Jakarta", country = "Indonesia", isDefault = true }); Assert.Equal(HttpStatusCode.OK, second.StatusCode); var update = await client.PutAsJsonAsync($"/api/user/address/{firstId}", new { label = "Home Updated", line1 = "3 New Road", city = "Bandung", country = "Indonesia", isDefault = false }); Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var deleted = await client.DeleteAsync($"/api/user/address/{firstId}"); Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode); var list = await client.GetFromJsonAsync<JsonDocument>("/api/user/address"); Assert.Single(list!.RootElement.GetProperty("data").EnumerateArray());
    }
    [Fact] public async Task Address_GetSpecificOwnedAddress_ShouldReturnAddress() { var client = await AddressClientAsync(); var created = await client.PostAsJsonAsync("/api/user/address", new { label = "Home", line1 = "1 Main Street", city = "Jakarta", country = "Indonesia", isDefault = true }); using var createdJson = JsonDocument.Parse(await created.Content.ReadAsStringAsync()); var id = createdJson.RootElement.GetProperty("data").GetProperty("id").GetGuid(); var response = await client.GetAsync($"/api/user/address/{id}"); Assert.Equal(HttpStatusCode.OK, response.StatusCode); using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()); Assert.Equal(id, json.RootElement.GetProperty("data").GetProperty("id").GetGuid()); }
    [Fact] public async Task Address_GetUnknownAddress_ShouldReturnNotFound() { var client = await AddressClientAsync(); var response = await client.GetAsync($"/api/user/address/{Guid.NewGuid()}"); Assert.Equal(HttpStatusCode.NotFound, response.StatusCode); using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()); Assert.False(json.RootElement.GetProperty("success").GetBoolean()); Assert.Equal("Resource not found", json.RootElement.GetProperty("message").GetString()); Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("traceId").GetString())); }
    [Fact] public async Task Address_GetOtherUsersAddress_ShouldReturnNotFound() { var first = await AddressClientAsync(); var created = await first.PostAsJsonAsync("/api/user/address", new { label = "Private", line1 = "1 Main Street", city = "Jakarta", country = "Indonesia", isDefault = true }); using var createdJson = JsonDocument.Parse(await created.Content.ReadAsStringAsync()); var id = createdJson.RootElement.GetProperty("data").GetProperty("id").GetGuid(); _client.DefaultRequestHeaders.Authorization = null; var second = await AddressClientAsync(); var response = await second.GetAsync($"/api/user/address/{id}"); Assert.Equal(HttpStatusCode.NotFound, response.StatusCode); using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()); Assert.False(json.RootElement.GetProperty("success").GetBoolean()); Assert.Equal("Resource not found", json.RootElement.GetProperty("message").GetString()); Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("traceId").GetString())); }
    [Fact] public async Task AddressValidation_ShouldReturnBadRequest() { var client = await AddressClientAsync(); var response = await client.PostAsJsonAsync("/api/user/address", new { label = "Invalid", line1 = "", city = "", country = "" }); Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode); }
}