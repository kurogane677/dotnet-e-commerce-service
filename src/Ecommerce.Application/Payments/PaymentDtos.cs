using System.Text.Json.Serialization;

namespace Ecommerce.Application.Payments;

public sealed record InitiatePaymentRequest(
    string Method = "midtrans"
);

public sealed record PaymentResponse(
    Guid Id,
    Guid OrderId,
    string Method,
    decimal Amount,
    string Status,
    string? SnapToken,
    string? RedirectUrl,
    string? TransactionRef,
    DateTime? PaidAt,
    DateTime CreatedAt
);

public sealed record MidtransNotificationDto(
    [property: JsonPropertyName("order_id")] string OrderId,
    [property: JsonPropertyName("status_code")] string StatusCode,
    [property: JsonPropertyName("gross_amount")] string GrossAmount,
    [property: JsonPropertyName("signature_key")] string SignatureKey,
    [property: JsonPropertyName("transaction_status")] string TransactionStatus,
    [property: JsonPropertyName("fraud_status")] string? FraudStatus = null,
    [property: JsonPropertyName("transaction_id")] string? TransactionId = null,
    [property: JsonPropertyName("payment_type")] string? PaymentType = null,
    [property: JsonPropertyName("settlement_time")] string? SettlementTime = null
);
