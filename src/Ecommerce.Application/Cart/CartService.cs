using Ecommerce.Application.Repositories;
using Ecommerce.Domain.Entities.Carts;
using Ecommerce.Domain.Entities.Product;

namespace Ecommerce.Application.Cart;

internal sealed class CartService(ICartRepository repository, IUnitOfWork unitOfWork) : ICartService
{
    public async Task<CartSummaryResponse> GetCartAsync(Guid userId, CancellationToken ct = default)
    {
        var items = await repository.GetUserCartAsync(userId, ct);
        return MapSummary(items);
    }

    public async Task<CartItemResponse> AddItemAsync(Guid userId, AddCartItemRequest request, CancellationToken ct = default)
    {
        if (request.Quantity <= 0)
            throw new ArgumentException("Quantity must be greater than zero");

        var product = await repository.FindProductForCartAsync(request.ProductId, ct)
            ?? throw new KeyNotFoundException("Product not found");

        if (!product.IsActive || product.DeletedAt is not null)
            throw new ArgumentException("Product is inactive or no longer available");

        var existingItem = await repository.FindCartItemByProductAsync(userId, request.ProductId, ct);
        var targetQuantity = (existingItem?.Quantity ?? 0) + request.Quantity;

        if (targetQuantity > product.StockQty)
            throw new ArgumentException($"Requested quantity exceeds available stock ({product.StockQty})");

        if (existingItem is not null)
        {
            existingItem.Quantity = targetQuantity;
            existingItem.Product = product;
            await unitOfWork.SaveChangesAsync(ct);
            return MapItem(existingItem);
        }

        var newItem = new CartItems
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ProductId = product.Id,
            Product = product,
            Quantity = request.Quantity,
            AddedAt = DateTime.UtcNow
        };

        await repository.AddCartItemAsync(newItem, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return MapItem(newItem);
    }

    public async Task<CartSummaryResponse> UpdateItemQuantityAsync(Guid userId, Guid cartItemId, UpdateCartItemRequest request, CancellationToken ct = default)
    {
        var item = await repository.FindCartItemAsync(userId, cartItemId, ct)
            ?? throw new KeyNotFoundException("Cart item not found");

        if (request.Quantity <= 0)
        {
            repository.RemoveCartItem(item);
            await unitOfWork.SaveChangesAsync(ct);
            return await GetCartAsync(userId, ct);
        }

        var product = await repository.FindProductForCartAsync(item.ProductId, ct)
            ?? throw new KeyNotFoundException("Product not found");

        if (!product.IsActive || product.DeletedAt is not null)
            throw new ArgumentException("Product is inactive or no longer available");

        if (request.Quantity > product.StockQty)
            throw new ArgumentException($"Requested quantity exceeds available stock ({product.StockQty})");

        item.Quantity = request.Quantity;
        item.Product = product;
        await unitOfWork.SaveChangesAsync(ct);

        return await GetCartAsync(userId, ct);
    }

    public async Task RemoveItemAsync(Guid userId, Guid cartItemId, CancellationToken ct = default)
    {
        var item = await repository.FindCartItemAsync(userId, cartItemId, ct)
            ?? throw new KeyNotFoundException("Cart item not found");

        repository.RemoveCartItem(item);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task ClearCartAsync(Guid userId, CancellationToken ct = default)
    {
        var items = await repository.GetUserCartAsync(userId, ct);
        if (items.Count > 0)
        {
            repository.ClearCart(items);
            await unitOfWork.SaveChangesAsync(ct);
        }
    }

    private static CartSummaryResponse MapSummary(IReadOnlyList<CartItems> items)
    {
        var mappedItems = items.Select(MapItem).ToList();
        var totalQuantity = mappedItems.Sum(x => x.Quantity);
        var totalAmount = mappedItems.Sum(x => x.Subtotal);
        return new CartSummaryResponse(mappedItems, totalQuantity, totalAmount);
    }

    private static CartItemResponse MapItem(CartItems item)
    {
        var unitPrice = item.Product?.Price ?? 0m;
        var subtotal = unitPrice * item.Quantity;
        var imageUrl = item.Product?.Images?
            .Where(x => x.IsPrimary)
            .Select(x => x.Url)
            .FirstOrDefault()
            ?? item.Product?.Images?
                .OrderBy(x => x.SortOrder)
                .Select(x => x.Url)
                .FirstOrDefault();

        return new CartItemResponse(
            item.Id,
            item.ProductId,
            item.Product?.Name ?? string.Empty,
            item.Product?.Sku ?? string.Empty,
            unitPrice,
            item.Quantity,
            subtotal,
            item.Product?.StockQty ?? 0,
            imageUrl,
            item.AddedAt
        );
    }
}
