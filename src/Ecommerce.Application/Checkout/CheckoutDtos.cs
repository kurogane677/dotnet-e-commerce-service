namespace Ecommerce.Application.Checkout;

public sealed record CheckoutItemRequest(
    Guid ProductId,
    int Quantity
);

public sealed record CheckoutRequest(
    Guid? ShippingAddressId,
    IReadOnlyList<CheckoutItemRequest>? Items = null
);

public sealed record OrderItemSummaryResponse(
    Guid Id,
    Guid ProductId,
    string ProductName,
    string Sku,
    int Quantity,
    decimal UnitPrice,
    decimal Subtotal
);

public sealed record CheckoutOrderResponse(
    Guid Id,
    Guid UserId,
    Guid? ShippingAddressId,
    string Status,
    decimal TotalAmount,
    IReadOnlyList<OrderItemSummaryResponse> Items,
    DateTime CreatedAt
);
