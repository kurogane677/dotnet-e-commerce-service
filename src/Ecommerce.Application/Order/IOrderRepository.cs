using Ecommerce.Domain.Entities.Transactions;

namespace Ecommerce.Application.Repositories;

internal interface IOrderRepository
{
    Task<IReadOnlyList<Orders>> GetOrdersByUserIdAsync(Guid userId, string? status = null, CancellationToken ct = default);
    Task<Orders?> GetOrderByIdAsync(Guid orderId, CancellationToken ct = default);
    Task<IReadOnlyList<Orders>> GetAllOrdersAsync(string? status = null, CancellationToken ct = default);
}
