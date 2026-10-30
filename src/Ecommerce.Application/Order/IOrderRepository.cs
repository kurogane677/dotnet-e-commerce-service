using Ecommerce.Domain.Entities.Transactions;

namespace Ecommerce.Application.Repositories;

internal interface IOrderRepository
{
    Task<IReadOnlyList<Orders>> GetOrdersByUserIdAsync(Guid userId, string? status = null, CancellationToken ct = default);
    Task<Orders?> GetOrderByIdAsync(Guid orderId, CancellationToken ct = default);
    Task<IReadOnlyList<Orders>> GetAllOrdersAsync(string? status = null, CancellationToken ct = default);
    Task<Orders?> FindOrderWithDetailsForUpdateAsync(Guid orderId, CancellationToken ct = default);
    Task<IReadOnlyList<Orders>> GetExpiredPendingOrdersAsync(DateTime expiredBefore, int limit = 50, CancellationToken ct = default);
    Task<bool> TryRestoreStockAsync(Guid productId, int quantity, CancellationToken ct = default);
}
