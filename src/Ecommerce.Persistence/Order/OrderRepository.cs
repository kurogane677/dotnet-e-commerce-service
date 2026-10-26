using Ecommerce.Application.Repositories;
using Ecommerce.Domain.Entities.Transactions;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Persistence.Order;

internal sealed class OrderRepository(DatabaseContext context) : IOrderRepository
{
    public async Task<IReadOnlyList<Orders>> GetOrdersByUserIdAsync(Guid userId, string? status = null, CancellationToken ct = default)
    {
        var query = context.Orders
            .AsNoTracking()
            .Where(o => o.UserId == userId);

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(o => o.Status == status);
        }

        return await query
            .Include(o => o.ShippingAddress)
            .Include(o => o.Items)
                .ThenInclude(i => i.Product)
            .Include(o => o.Payments)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<Orders?> GetOrderByIdAsync(Guid orderId, CancellationToken ct = default)
    {
        return await context.Orders
            .AsNoTracking()
            .Where(o => o.Id == orderId)
            .Include(o => o.ShippingAddress)
            .Include(o => o.Items)
                .ThenInclude(i => i.Product)
            .Include(o => o.Payments)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<Orders>> GetAllOrdersAsync(string? status = null, CancellationToken ct = default)
    {
        var query = context.Orders.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(o => o.Status == status);
        }

        return await query
            .Include(o => o.ShippingAddress)
            .Include(o => o.Items)
                .ThenInclude(i => i.Product)
            .Include(o => o.Payments)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(ct);
    }
}
