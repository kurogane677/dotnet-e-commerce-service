namespace Ecommerce.Application.Order;

public interface IOrderService
{
    Task<IReadOnlyList<OrderResponse>> GetUserOrdersAsync(Guid userId, string? status = null, CancellationToken ct = default);
    Task<OrderResponse> GetOrderByIdAsync(Guid orderId, Guid userId, bool isAdmin, CancellationToken ct = default);
    Task<IReadOnlyList<OrderResponse>> GetAllOrdersAsync(string? status = null, CancellationToken ct = default);
    Task<OrderResponse> CancelOrderAsync(Guid orderId, Guid userId, bool isAdmin, CancellationToken ct = default);
    Task<int> CancelExpiredOrdersAsync(TimeSpan ttl, int limit = 50, CancellationToken ct = default);
}
