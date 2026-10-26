namespace Ecommerce.Application.Payments;

public interface IPaymentWebhookHandler
{
    Task<bool> CanHandleAsync(MidtransNotificationDto notification, CancellationToken ct = default);
    Task<bool> HandleAsync(MidtransNotificationDto notification, CancellationToken ct = default);
}
