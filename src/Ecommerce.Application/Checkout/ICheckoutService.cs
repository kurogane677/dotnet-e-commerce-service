namespace Ecommerce.Application.Checkout;

public interface ICheckoutService
{
    Task<CheckoutOrderResponse> CheckoutAsync(Guid userId, CheckoutRequest request, string? idempotencyKey, CancellationToken ct = default);
}
