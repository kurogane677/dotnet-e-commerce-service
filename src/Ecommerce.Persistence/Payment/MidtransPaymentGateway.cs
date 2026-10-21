using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ecommerce.Application.Common.Payment;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ecommerce.Persistence.Payment;

internal sealed class MidtransPaymentGateway(
    HttpClient httpClient,
    IOptions<MidtransOptions> options,
    ILogger<MidtransPaymentGateway> logger) : IPaymentGateway
{
    private readonly MidtransOptions _options = options.Value;

    public async Task<PaymentTokenResult> CreateSnapTransactionAsync(PaymentTransactionRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_options.ServerKey))
        {
            throw new InvalidOperationException("Midtrans ServerKey is not configured.");
        }

        var payload = new
        {
            transaction_details = new
            {
                order_id = request.OrderId.ToString(),
                gross_amount = (long)Math.Round(request.GrossAmount)
            },
            customer_details = new
            {
                first_name = request.CustomerFirstName,
                email = request.CustomerEmail
            },
            item_details = request.Items?.Select(i => new
            {
                id = i.Id,
                price = (long)Math.Round(i.Price),
                quantity = i.Quantity,
                name = i.Name.Length > 50 ? i.Name[..50] : i.Name
            }).ToList()
        };

        var jsonContent = JsonSerializer.Serialize(payload);
        using var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

        var basicAuth = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_options.ServerKey}:"));
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, _options.SnapApiUrl)
        {
            Content = content
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Basic", basicAuth);
        httpRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        var response = await httpClient.SendAsync(httpRequest, ct);
        var responseBody = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            logger.LogError("Midtrans Snap error: HTTP {StatusCode} - {Body}", response.StatusCode, responseBody);
            throw new InvalidOperationException($"Midtrans Snap API failed: {responseBody}");
        }

        using var doc = JsonDocument.Parse(responseBody);
        var token = doc.RootElement.GetProperty("token").GetString() ?? string.Empty;
        var redirectUrl = doc.RootElement.GetProperty("redirect_url").GetString() ?? string.Empty;

        return new PaymentTokenResult(token, redirectUrl);
    }

    public bool VerifySignature(string orderId, string statusCode, string grossAmount, string signatureKey)
    {
        if (string.IsNullOrWhiteSpace(_options.ServerKey) || string.IsNullOrWhiteSpace(signatureKey))
        {
            return false;
        }

        var raw = $"{orderId}{statusCode}{grossAmount}{_options.ServerKey}";
        var computedHash = Convert.ToHexStringLower(SHA512.HashData(Encoding.UTF8.GetBytes(raw)));

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(computedHash),
            Encoding.UTF8.GetBytes(signatureKey.ToLowerInvariant())
        );
    }
}
