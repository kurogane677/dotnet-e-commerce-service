using Ecommerce.Domain.Entities.Carts;
using Ecommerce.Domain.Entities.Product;
using Ecommerce.Domain.Entities.Transactions;
using UserAddress = Ecommerce.Domain.Entities.User.Addresses;

namespace Ecommerce.Application.Repositories;

internal interface ICheckoutRepository
{
    Task<IReadOnlyList<CartItems>> GetUserCartItemsWithProductAsync(Guid userId, CancellationToken ct = default);
    Task<UserAddress?> FindUserAddressAsync(Guid userId, Guid addressId, CancellationToken ct = default);
    Task<Orders?> FindOrderByIdempotencyKeyAsync(Guid actorId, string idempotencyKey, CancellationToken ct = default);
    Task<Products?> FindProductByIdAsync(Guid productId, CancellationToken ct = default);
    Task<bool> TryDecrementStockAsync(Guid productId, int quantity, CancellationToken ct = default);
    Task AddOrderAsync(Orders order, CancellationToken ct = default);
    void RemoveCartItems(IEnumerable<CartItems> cartItems);
}
