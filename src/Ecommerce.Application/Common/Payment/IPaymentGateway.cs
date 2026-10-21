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

public interface IPaymentGateway
{
    Task<PaymentTokenResult> CreateSnapTransactionAsync(PaymentTransactionRequest request, CancellationToken ct = default);
    bool VerifySignature(string orderId, string statusCode, string grossAmount, string signatureKey);
}
