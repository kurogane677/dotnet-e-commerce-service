using Ecommerce.Application.Repositories;
using Ecommerce.Domain.Entities.Carts;
using Ecommerce.Domain.Entities.Product;
using Ecommerce.Domain.Entities.Transactions;
using UserAddress = Ecommerce.Domain.Entities.User.Addresses;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Persistence.Repositories.Checkout;

internal sealed class CheckoutRepository(DatabaseContext context) : ICheckoutRepository
{
    public async Task<IReadOnlyList<CartItems>> GetUserCartItemsWithProductAsync(Guid userId, CancellationToken ct = default)
    {
        return await context.CartItems
            .Include(x => x.Product)
            .Where(x => x.UserId == userId)
            .OrderBy(x => x.AddedAt)
            .ToListAsync(ct);
    }

    public Task<UserAddress?> FindUserAddressAsync(Guid userId, Guid addressId, CancellationToken ct = default)
    {
        return context.Addresses
            .FirstOrDefaultAsync(x => x.UserId == userId && x.Id == addressId, ct);
    }

    public Task<Orders?> FindOrderByIdempotencyKeyAsync(Guid actorId, string idempotencyKey, CancellationToken ct = default)
    {
        return context.Orders
            .Include(x => x.Items)
            .ThenInclude(x => x.Product)
            .FirstOrDefaultAsync(x => x.IdempotencyActorId == actorId && x.IdempotencyKey == idempotencyKey, ct);
    }

    public Task<Products?> FindProductByIdAsync(Guid productId, CancellationToken ct = default)
    {
        return context.Products.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == productId, ct);
    }

    public async Task<bool> TryDecrementStockAsync(Guid productId, int quantity, CancellationToken ct = default)
    {
        if (context.Database.IsNpgsql())
        {
            var rowsAffected = await context.Database.ExecuteSqlRawAsync(
                "UPDATE master.products SET stock_qty = stock_qty - {0} WHERE id = {1} AND stock_qty >= {0} AND is_active = true AND deleted_at IS NULL",
                [quantity, productId],
                ct);

            return rowsAffected > 0;
        }

        // In-memory / Fallback concurrency check
        var product = await context.Products.FirstOrDefaultAsync(x => x.Id == productId, ct);
        if (product == null || product.StockQty < quantity || !product.IsActive || product.DeletedAt.HasValue)
        {
            return false;
        }

        product.StockQty -= quantity;
        return true;
    }

    public async Task AddOrderAsync(Orders order, CancellationToken ct = default)
    {
        await context.Orders.AddAsync(order, ct);
    }

    public void RemoveCartItems(IEnumerable<CartItems> cartItems)
    {
        context.CartItems.RemoveRange(cartItems);
    }
}
