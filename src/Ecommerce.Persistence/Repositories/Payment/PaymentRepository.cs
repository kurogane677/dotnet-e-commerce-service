using Ecommerce.Application.Repositories;
using Ecommerce.Domain.Entities.Transactions;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Persistence.Repositories.Payment;

internal sealed class PaymentRepository(DatabaseContext context) : IPaymentRepository
{
    public async Task<Orders?> FindOrderWithDetailsAsync(Guid orderId, CancellationToken ct = default)
    {
        return await context.Orders
            .Include(x => x.User)
            .Include(x => x.Items)
            .ThenInclude(x => x.Product)
            .FirstOrDefaultAsync(x => x.Id == orderId, ct);
    }

    public async Task<Payments?> FindPaymentByOrderIdAsync(Guid orderId, CancellationToken ct = default)
    {
        return await context.Payments
            .FirstOrDefaultAsync(x => x.OrderId == orderId, ct);
    }

    public async Task<IReadOnlyList<Payments>> GetPaymentsByOrderIdAsync(Guid orderId, CancellationToken ct = default)
    {
        return await context.Payments
            .Where(x => x.OrderId == orderId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task AddPaymentAsync(Payments payment, CancellationToken ct = default)
    {
        await context.Payments.AddAsync(payment, ct);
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
