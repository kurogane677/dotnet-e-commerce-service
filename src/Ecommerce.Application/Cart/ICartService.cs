namespace Ecommerce.Application.Cart;

public interface ICartService
{
    Task<CartSummaryResponse> GetCartAsync(Guid userId, CancellationToken ct = default);
    Task<CartItemResponse> AddItemAsync(Guid userId, AddCartItemRequest request, CancellationToken ct = default);
    Task<CartSummaryResponse> UpdateItemQuantityAsync(Guid userId, Guid cartItemId, UpdateCartItemRequest request, CancellationToken ct = default);
    Task RemoveItemAsync(Guid userId, Guid cartItemId, CancellationToken ct = default);
    Task ClearCartAsync(Guid userId, CancellationToken ct = default);
}
