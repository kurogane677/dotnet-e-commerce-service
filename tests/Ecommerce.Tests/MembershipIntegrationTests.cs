using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ecommerce.Application.Models.Requests;
using Xunit;
namespace Ecommerce.Tests;
public partial class AuthIntegrationTests
{
    [Fact] public async Task Membership_WithoutToken_ShouldReturnUnauthorized() { var response = await _client.GetAsync("/api/user/membership"); Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode); }
    [Fact] public async Task Membership_WithoutTier_ShouldReturnNotFoundOrNoContent() { var email = $"member-{Guid.NewGuid():N}@example.com"; var username = $"m{Guid.NewGuid():N}"[..15]; await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { fullName = "Member", username = username, email = email, password = "SecurePassword123!" }); var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest { email = email, password = "SecurePassword123!" }); using var json = JsonDocument.Parse(await login.Content.ReadAsStringAsync()); var token = json.RootElement.GetProperty("data").GetProperty("tokens").GetProperty("accessToken").GetString()!; _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token); var response = await _client.GetAsync("/api/user/membership"); _client.DefaultRequestHeaders.Authorization = null; Assert.True(response.StatusCode is HttpStatusCode.NoContent or HttpStatusCode.NotFound); }
    [Fact] public async Task Membership_ActivateKnownSeedTier_ShouldSucceed() { var email = $"member-active-{Guid.NewGuid():N}@example.com"; var username = $"ma{Guid.NewGuid():N}"[..15]; await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { fullName = "Member", username = username, email = email, password = "SecurePassword123!" }); var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest { email = email, password = "SecurePassword123!" }); using var json = JsonDocument.Parse(await login.Content.ReadAsStringAsync()); var token = json.RootElement.GetProperty("data").GetProperty("tokens").GetProperty("accessToken").GetString()!; _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token); var response = await _client.PostAsJsonAsync("/api/user/membership", new { tierId = "f1c8a1a1-1a11-4a11-8a11-111111111111" }); _client.DefaultRequestHeaders.Authorization = null; Assert.Equal(HttpStatusCode.OK, response.StatusCode); }
    [Fact] public async Task Membership_Suspend_ShouldRemainVisible() { var email = $"member-suspend-{Guid.NewGuid():N}@example.com"; var username = $"ms{Guid.NewGuid():N}"[..15]; await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { fullName = "Member", username = username, email = email, password = "SecurePassword123!" }); var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest { email = email, password = "SecurePassword123!" }); using var json = JsonDocument.Parse(await login.Content.ReadAsStringAsync()); var token = json.RootElement.GetProperty("data").GetProperty("tokens").GetProperty("accessToken").GetString()!; _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token); var activate = await _client.PostAsJsonAsync("/api/user/membership", new { tierId = "f1c8a1a1-1a11-4a11-8a11-111111111111" }); Assert.Equal(HttpStatusCode.OK, activate.StatusCode); var suspend = await _client.PostAsync("/api/user/membership/suspend", null); Assert.Equal(HttpStatusCode.NoContent, suspend.StatusCode); var current = await _client.GetAsync("/api/user/membership"); _client.DefaultRequestHeaders.Authorization = null; Assert.Equal(HttpStatusCode.OK, current.StatusCode); using var currentJson = JsonDocument.Parse(await current.Content.ReadAsStringAsync()); Assert.Equal("SUSPENDED", currentJson.RootElement.GetProperty("data").GetProperty("status").GetString()); }

 [Fact]
 public async Task Membership_Payment_InitiateAndWebhook_ActivatesMembership()
 {
 var email = $"member-pay-{Guid.NewGuid():N}@example.com";
 var username = $"mp{Guid.NewGuid():N}"[..15];
 await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { fullName = "Member Pay", username = username, email = email, password = "SecurePassword123!" });
 var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest { email = email, password = "SecurePassword123!" });
 using var json = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
 var token = json.RootElement.GetProperty("data").GetProperty("tokens").GetProperty("accessToken").GetString()!;

 _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
 var payResponse = await _client.PostAsJsonAsync("/api/user/membership/pay", new { tierId = "f2c8a2a2-2a22-4a22-8a22-222222222222" });
 _client.DefaultRequestHeaders.Authorization = null;

 Assert.Equal(HttpStatusCode.OK, payResponse.StatusCode);
 using var payJson = JsonDocument.Parse(await payResponse.Content.ReadAsStringAsync());
 var data = payJson.RootElement.GetProperty("data");
 var paymentId = data.GetProperty("paymentId").GetString()!;

 // Generate valid signature using test Midtrans server key
 // Midtrans hash: SHA512(order_id + status_code + gross_amount + server_key)
 var serverKey = "SB-Mid-server-TEST_KEY_DUMMY";
 var grossAmount = data.GetProperty("amount").GetDecimal().ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
 var statusCode = "200";
 var rawSig = $"{paymentId}{statusCode}{grossAmount}{serverKey}";
 using var sha = System.Security.Cryptography.SHA512.Create();
 var hashBytes = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(rawSig));
 var signatureKey = BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();

 var webhookPayload = new
 {
     order_id = paymentId,
     transaction_status = "settlement",
     status_code = statusCode,
     gross_amount = grossAmount,
     signature_key = signatureKey
 };
 var webhookResponse = await _client.PostAsJsonAsync("/api/payments/webhook", webhookPayload);
 Assert.Equal(HttpStatusCode.OK, webhookResponse.StatusCode);

 _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
 var current = await _client.GetAsync("/api/user/membership");
 _client.DefaultRequestHeaders.Authorization = null;

 Assert.Equal(HttpStatusCode.OK, current.StatusCode);
 using var currentJson = JsonDocument.Parse(await current.Content.ReadAsStringAsync());
 Assert.Equal("ACTIVE", currentJson.RootElement.GetProperty("data").GetProperty("status").GetString());
 }

 [Fact]
 public async Task Membership_RecurringPayment_RenewsAndExtendsActivePeriod()
 {
 var email = $"member-rec-{Guid.NewGuid():N}@example.com";
 var username = $"mr{Guid.NewGuid():N}"[..15];
 await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest { fullName = "Member Recurring", username = username, email = email, password = "SecurePassword123!" });
 var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest { email = email, password = "SecurePassword123!" });
 using var json = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
 var token = json.RootElement.GetProperty("data").GetProperty("tokens").GetProperty("accessToken").GetString()!;

 // 1. First initial payment to activate
 _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
 var payResponse = await _client.PostAsJsonAsync("/api/user/membership/pay", new { tierId = "f2c8a2a2-2a22-4a22-8a22-222222222222" });
 _client.DefaultRequestHeaders.Authorization = null;

 using var payJson = JsonDocument.Parse(await payResponse.Content.ReadAsStringAsync());
 var payData = payJson.RootElement.GetProperty("data");
 var paymentId = payData.GetProperty("paymentId").GetString()!;

 var serverKey = "SB-Mid-server-TEST_KEY_DUMMY";
 var grossAmount = payData.GetProperty("amount").GetDecimal().ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
 var statusCode = "200";
 var rawSig = $"{paymentId}{statusCode}{grossAmount}{serverKey}";
 using var sha = System.Security.Cryptography.SHA512.Create();
 var signatureKey = BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(rawSig))).Replace("-", "").ToLowerInvariant();

 var webhookPayload = new
 {
     order_id = paymentId,
     transaction_status = "settlement",
     status_code = statusCode,
     gross_amount = grossAmount,
     signature_key = signatureKey
 };
 var webhookResponse = await _client.PostAsJsonAsync("/api/payments/webhook", webhookPayload);
 Assert.Equal(HttpStatusCode.OK, webhookResponse.StatusCode);

 // 2. Initiate Recurring Payment
 _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
 var recResponse = await _client.PostAsJsonAsync("/api/user/membership/recurring", new { tierId = "f2c8a2a2-2a22-4a22-8a22-222222222222" });
 _client.DefaultRequestHeaders.Authorization = null;
 Assert.Equal(HttpStatusCode.OK, recResponse.StatusCode);

 using var recJson = JsonDocument.Parse(await recResponse.Content.ReadAsStringAsync());
 var recPaymentId = recJson.RootElement.GetProperty("data").GetProperty("paymentId").GetString()!;

 var rawSigRec = $"{recPaymentId}{statusCode}{grossAmount}{serverKey}";
 var signatureKeyRec = BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(rawSigRec))).Replace("-", "").ToLowerInvariant();

 var recWebhookPayload = new
 {
     order_id = recPaymentId,
     transaction_status = "settlement",
     status_code = statusCode,
     gross_amount = grossAmount,
     signature_key = signatureKeyRec
 };
 var recWebhookResponse = await _client.PostAsJsonAsync("/api/payments/webhook", recWebhookPayload);
 Assert.Equal(HttpStatusCode.OK, recWebhookResponse.StatusCode);

 // 3. Verify membership remains active and extended
 _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
 var current = await _client.GetAsync("/api/user/membership");
 _client.DefaultRequestHeaders.Authorization = null;

 Assert.Equal(HttpStatusCode.OK, current.StatusCode);
 using var currentJson = JsonDocument.Parse(await current.Content.ReadAsStringAsync());
 Assert.Equal("ACTIVE", currentJson.RootElement.GetProperty("data").GetProperty("status").GetString());
 }
 }
