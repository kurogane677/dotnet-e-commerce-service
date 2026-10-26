namespace Ecommerce.Application.Payments;

public interface IPaymentService
{
    Task<PaymentResponse> InitiateOrderPaymentAsync(Guid actorId, string actorRole, Guid orderId, InitiatePaymentRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<PaymentResponse>> GetOrderPaymentsAsync(Guid actorId, string actorRole, Guid orderId, CancellationToken ct = default);
    Task<bool> HandleWebhookNotificationAsync(MidtransNotificationDto notification, CancellationToken ct = default);
    Task<bool> HandleCallbackNotificationAsync(Guid orderId, string statusCode, string transactionStatus, CancellationToken ct = default);
}
