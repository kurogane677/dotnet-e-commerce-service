namespace Ecommerce.Application.Cart;

public sealed record CartItemResponse(
    Guid Id,
    Guid ProductId,
    string ProductName,
    string ProductSku,
    decimal UnitPrice,
    int Quantity,
    decimal Subtotal,
    int AvailableStock,
    string? ImageUrl,
    DateTime AddedAt
);

public sealed record CartSummaryResponse(
    IReadOnlyList<CartItemResponse> Items,
    int TotalQuantity,
    decimal TotalAmount
);

public sealed record AddCartItemRequest(
    Guid ProductId,
    int Quantity
);

public sealed record UpdateCartItemRequest(
    int Quantity
);
