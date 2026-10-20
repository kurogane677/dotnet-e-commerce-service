using Ecommerce.Domain.Entities.Carts;
using Ecommerce.Domain.Entities.Product;

namespace Ecommerce.Application.Repositories;

internal interface ICartRepository
{
    Task<IReadOnlyList<CartItems>> GetUserCartAsync(Guid userId, CancellationToken ct = default);
    Task<CartItems?> FindCartItemAsync(Guid userId, Guid cartItemId, CancellationToken ct = default);
    Task<CartItems?> FindCartItemByProductAsync(Guid userId, Guid productId, CancellationToken ct = default);
    Task<Products?> FindProductForCartAsync(Guid productId, CancellationToken ct = default);
    Task AddCartItemAsync(CartItems item, CancellationToken ct = default);
    void RemoveCartItem(CartItems item);
    void ClearCart(IEnumerable<CartItems> items);
}
