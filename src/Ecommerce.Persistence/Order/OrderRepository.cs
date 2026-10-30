using Ecommerce.Application.Repositories;
using Ecommerce.Domain.Commons.Enums;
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

    public async Task<Orders?> FindOrderWithDetailsForUpdateAsync(Guid orderId, CancellationToken ct = default)
    {
        return await context.Orders
            .Include(o => o.ShippingAddress)
            .Include(o => o.Items)
                .ThenInclude(i => i.Product)
            .Include(o => o.Payments)
            .FirstOrDefaultAsync(o => o.Id == orderId, ct);
    }

    public async Task<IReadOnlyList<Orders>> GetExpiredPendingOrdersAsync(DateTime expiredBefore, int limit = 50, CancellationToken ct = default)
    {
        return await context.Orders
            .Where(o => o.Status == STATUS.PENDING.ToString() && o.CreatedAt <= expiredBefore)
            .OrderBy(o => o.CreatedAt)
            .Take(limit)
            .Include(o => o.ShippingAddress)
            .Include(o => o.Items)
                .ThenInclude(i => i.Product)
            .Include(o => o.Payments)
            .ToListAsync(ct);
    }

    public async Task<bool> TryRestoreStockAsync(Guid productId, int quantity, CancellationToken ct = default)
    {
        if (context.Database.IsNpgsql())
        {
            var rowsAffected = await context.Database.ExecuteSqlRawAsync(
                "UPDATE master.products SET stock_qty = stock_qty + {0} WHERE id = {1} AND deleted_at IS NULL",
                [quantity, productId],
                ct);

            return rowsAffected > 0;
        }

        // In-memory fallback
        var product = await context.Products.FirstOrDefaultAsync(x => x.Id == productId, ct);
        if (product == null)
        {
            return false;
        }

        product.StockQty += quantity;
        return true;
    }
}
