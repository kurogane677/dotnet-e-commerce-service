using Ecommerce.Application.Repositories;
using Ecommerce.Domain.Entities.Carts;
using Ecommerce.Domain.Entities.Product;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Persistence.Repositories.Cart;

internal sealed class CartRepository(DatabaseContext context) : ICartRepository
{
    public async Task<IReadOnlyList<CartItems>> GetUserCartAsync(Guid userId, CancellationToken ct = default)
    {
        return await context.CartItems
            .Include(x => x.Product)
                .ThenInclude(p => p.Images)
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.AddedAt)
            .ToListAsync(ct);
    }

    public Task<CartItems?> FindCartItemAsync(Guid userId, Guid cartItemId, CancellationToken ct = default)
    {
        return context.CartItems
            .Include(x => x.Product)
                .ThenInclude(p => p.Images)
            .FirstOrDefaultAsync(x => x.UserId == userId && x.Id == cartItemId, ct);
    }

    public Task<CartItems?> FindCartItemByProductAsync(Guid userId, Guid productId, CancellationToken ct = default)
    {
        return context.CartItems
            .Include(x => x.Product)
                .ThenInclude(p => p.Images)
            .FirstOrDefaultAsync(x => x.UserId == userId && x.ProductId == productId, ct);
    }

    public Task<Products?> FindProductForCartAsync(Guid productId, CancellationToken ct = default)
    {
        return context.Products
            .IgnoreQueryFilters()
            .Include(p => p.Images)
            .FirstOrDefaultAsync(x => x.Id == productId, ct);
    }

    public async Task AddCartItemAsync(CartItems item, CancellationToken ct = default)
    {
        await context.CartItems.AddAsync(item, ct);
    }

    public void RemoveCartItem(CartItems item)
    {
        context.CartItems.Remove(item);
    }

    public void ClearCart(IEnumerable<CartItems> items)
    {
        context.CartItems.RemoveRange(items);
    }
}
