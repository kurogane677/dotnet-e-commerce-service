using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Ecommerce.Application.Common.Payment;

namespace Ecommerce.Persistence.Payment;

public sealed class InMemoryPaymentGateway : IPaymentGateway
{
    public ConcurrentDictionary<Guid, PaymentTransactionRequest> CreatedTransactions { get; } = new();
    public string ServerKey { get; set; } = "SB-Mid-server-TEST_KEY_DUMMY";

    public Task<PaymentTokenResult> CreateSnapTransactionAsync(PaymentTransactionRequest request, CancellationToken ct = default)
    {
        CreatedTransactions[request.OrderId] = request;
        var token = $"snap-token-{Guid.NewGuid():N}";
        var redirectUrl = GetRedirectUrl(token);
        return Task.FromResult(new PaymentTokenResult(token, redirectUrl));
    }

    // Statuses a test sets up, keyed by order_id; unknown ones behave like Midtrans' 404
    public ConcurrentDictionary<string, PaymentTransactionStatus> TransactionStatuses { get; } = new();

    public Task<PaymentTransactionStatus?> GetTransactionStatusAsync(string orderId, CancellationToken ct = default) =>
        Task.FromResult(TransactionStatuses.TryGetValue(orderId, out var status) ? status : null);

    public string GetRedirectUrl(string snapToken) => $"https://app.sandbox.midtrans.com/snap/v4/redirection/{snapToken}";

    public bool VerifySignature(string orderId, string statusCode, string grossAmount, string signatureKey)
    {
        if (string.IsNullOrWhiteSpace(ServerKey) || string.IsNullOrWhiteSpace(signatureKey))
        {
            return false;
        }

        var raw = $"{orderId}{statusCode}{grossAmount}{ServerKey}";
        var computedHash = Convert.ToHexStringLower(SHA512.HashData(Encoding.UTF8.GetBytes(raw)));

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(computedHash),
            Encoding.UTF8.GetBytes(signatureKey.ToLowerInvariant())
        );
    }

    public string GenerateValidSignature(string orderId, string statusCode, string grossAmount)
    {
        var raw = $"{orderId}{statusCode}{grossAmount}{ServerKey}";
        return Convert.ToHexStringLower(SHA512.HashData(Encoding.UTF8.GetBytes(raw)));
    }
}
