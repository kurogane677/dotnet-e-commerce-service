using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ecommerce.Application.Repositories;
using Ecommerce.Common.Errors;
using Ecommerce.Domain.Commons.Enums;
using Ecommerce.Domain.Entities.Carts;
using Ecommerce.Domain.Entities.Product;
using Ecommerce.Domain.Entities.Transactions;

namespace Ecommerce.Application.Checkout;

internal sealed class CheckoutService(ICheckoutRepository repository, IUnitOfWork unitOfWork) : ICheckoutService
{
    public async Task<CheckoutOrderResponse> CheckoutAsync(
        Guid userId,
        CheckoutRequest request,
        string? idempotencyKey,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            throw new ArgumentException("Idempotency-Key header is required");
        }

        var key = idempotencyKey.Trim();
        var fingerprint = ComputeFingerprint(request);

        // Check if previously executed
        var existingOrder = await repository.FindOrderByIdempotencyKeyAsync(userId, key, ct);
        if (existingOrder is not null)
        {
            if (!string.Equals(existingOrder.IdempotencyFingerprint, fingerprint, StringComparison.Ordinal))
            {
                throw new ConflictException("Idempotency-Key was already used with a different request");
            }
            return MapOrderToResponse(existingOrder);
        }

        // Validate shipping address if provided
        if (request.ShippingAddressId.HasValue)
        {
            var address = await repository.FindUserAddressAsync(userId, request.ShippingAddressId.Value, ct);
            if (address is null)
            {
                throw new KeyNotFoundException("Shipping address not found");
            }
        }

        // Determine items to checkout: explicit items from request or active user cart items
        List<(Products Product, int Quantity)> itemsToCheckout = [];
        List<CartItems> cartItemsToRemove = [];

        if (request.Items != null && request.Items.Count > 0)
        {
            foreach (var item in request.Items)
            {
                if (item.Quantity <= 0)
                {
                    throw new ArgumentException("Item quantity must be greater than zero");
                }

                var product = await repository.FindProductByIdAsync(item.ProductId, ct);
                if (product is null || !product.IsActive || product.DeletedAt.HasValue)
                {
                    throw new KeyNotFoundException($"Product '{item.ProductId}' not found or inactive");
                }

                itemsToCheckout.Add((product, item.Quantity));
            }
        }
        else
        {
            var userCartItems = await repository.GetUserCartItemsWithProductAsync(userId, ct);
            if (userCartItems.Count == 0)
            {
                throw new ArgumentException("Cart is empty");
            }

            foreach (var cartItem in userCartItems)
            {
                var product = cartItem.Product;
                if (product is null || !product.IsActive || product.DeletedAt.HasValue)
                {
                    throw new KeyNotFoundException($"Product '{cartItem.ProductId}' in cart is unavailable");
                }

                itemsToCheckout.Add((product, cartItem.Quantity));
                cartItemsToRemove.Add(cartItem);
            }
        }

        // Atomic inventory deduction with rollback
        List<(Guid ProductId, int Quantity)> decrementedProducts = [];
        try
        {
            foreach (var (product, qty) in itemsToCheckout)
            {
                var success = await repository.TryDecrementStockAsync(product.Id, qty, ct);
                if (!success)
                {
                    throw new ArgumentException($"Insufficient stock for product '{product.Name}'");
                }
                decrementedProducts.Add((product.Id, qty));
            }

            var order = new Orders
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                ShippingAddressId = request.ShippingAddressId,
                Status = STATUS.PENDING.ToString(),
                TotalAmount = itemsToCheckout.Sum(x => x.Product.Price * x.Quantity),
                IdempotencyActorId = userId,
                IdempotencyKey = key,
                IdempotencyFingerprint = fingerprint,
                CreatedAt = DateTime.UtcNow
            };

            foreach (var (product, qty) in itemsToCheckout)
            {
                order.Items.Add(new OrderItems
                {
                    Id = Guid.NewGuid(),
                    OrderId = order.Id,
                    ProductId = product.Id,
                    Product = product,
                    Quantity = qty,
                    UnitPrice = product.Price, // Snapshot price
                    CreatedAt = DateTime.UtcNow
                });
            }

            await repository.AddOrderAsync(order, ct);

            if (cartItemsToRemove.Count > 0)
            {
                repository.RemoveCartItems(cartItemsToRemove);
            }

            await unitOfWork.SaveChangesAsync(ct);
            return MapOrderToResponse(order);
        }
        catch (Exception ex)
        {
            // Revert decremented stock if transaction fails before commit
            foreach (var (productId, qty) in decrementedProducts)
            {
                await repository.TryDecrementStockAsync(productId, -qty, CancellationToken.None);
            }

            if (IsUniqueConstraintViolation(ex))
            {
                var replayed = await repository.FindOrderByIdempotencyKeyAsync(userId, key, ct);
                if (replayed is not null)
                {
                    if (!string.Equals(replayed.IdempotencyFingerprint, fingerprint, StringComparison.Ordinal))
                    {
                        throw new ConflictException("Idempotency-Key was already used with a different request");
                    }
                    return MapOrderToResponse(replayed);
                }
            }

            throw;
        }
    }

    private static bool IsUniqueConstraintViolation(Exception ex)
    {
        for (var current = ex; current is not null; current = current.InnerException)
        {
            var message = current.Message;
            if (message.Contains("unique constraint", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("23505", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("ix_orders_idempotency_actor_id_idempotency_key", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private static string ComputeFingerprint(CheckoutRequest request)
    {
        var normalized = new
        {
            ShippingAddressId = request.ShippingAddressId?.ToString("D"),
            Items = request.Items?
                .OrderBy(x => x.ProductId)
                .Select(x => new { ProductId = x.ProductId.ToString("D"), x.Quantity })
                .ToList()
        };

        var json = JsonSerializer.Serialize(normalized);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(json));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static CheckoutOrderResponse MapOrderToResponse(Orders order)
    {
        var items = order.Items.Select(i => new OrderItemSummaryResponse(
            i.Id,
            i.ProductId,
            i.Product?.Name ?? string.Empty,
            i.Product?.Sku ?? string.Empty,
            i.Quantity,
            i.UnitPrice,
            i.UnitPrice * i.Quantity
        )).ToList();

        return new CheckoutOrderResponse(
            order.Id,
            order.UserId,
            order.ShippingAddressId,
            order.Status,
            order.TotalAmount,
            items,
            order.CreatedAt
        );
    }
}
