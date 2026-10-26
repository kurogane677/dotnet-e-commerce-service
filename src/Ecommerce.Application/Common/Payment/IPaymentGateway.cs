namespace Ecommerce.Application.Common.Payment;

public sealed record PaymentTokenResult(
    string Token,
    string RedirectUrl
);

public sealed record PaymentTransactionRequest(
    Guid OrderId,
    decimal GrossAmount,
    string CustomerFirstName,
    string CustomerEmail,
    IReadOnlyList<PaymentItemDetail>? Items = null
);

public sealed record PaymentItemDetail(
    string Id,
    decimal Price,
    int Quantity,
    string Name
);

// Midtrans' own record of a transaction (Status API). It carries the same signed fields as a
// webhook notification, so it goes through the same verification and handlers.
public sealed record PaymentTransactionStatus(
    string OrderId,
    string StatusCode,
    string GrossAmount,
    string SignatureKey,
    string TransactionStatus,
    string? FraudStatus,
    string? TransactionId,
    string? PaymentType
);

public interface IPaymentGateway
{
    Task<PaymentTokenResult> CreateSnapTransactionAsync(PaymentTransactionRequest request, CancellationToken ct = default);
    bool VerifySignature(string orderId, string statusCode, string grossAmount, string signatureKey);

    // null when Midtrans has no transaction for this order_id yet (Snap opened, no method chosen)
    Task<PaymentTransactionStatus?> GetTransactionStatusAsync(string orderId, CancellationToken ct = default);

    // The Snap page of an existing token, so an unfinished payment can be reopened
    string GetRedirectUrl(string snapToken);
}
