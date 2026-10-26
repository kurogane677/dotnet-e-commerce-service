namespace Ecommerce.Application.Payments;

public interface IPaymentService
{
    Task<PaymentResponse> InitiateOrderPaymentAsync(Guid actorId, string actorRole, Guid orderId, InitiatePaymentRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<PaymentResponse>> GetOrderPaymentsAsync(Guid actorId, string actorRole, Guid orderId, CancellationToken ct = default);
    Task<bool> HandleWebhookNotificationAsync(MidtransNotificationDto notification, CancellationToken ct = default);
    // Re-checks the transaction with Midtrans; returns its transaction_status, or null when Midtrans has none yet
    Task<string?> HandleCallbackNotificationAsync(string orderId, CancellationToken ct = default);
}
