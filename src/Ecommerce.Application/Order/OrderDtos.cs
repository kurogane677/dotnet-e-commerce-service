namespace Ecommerce.Application.Order;

public sealed record OrderItemSummaryResponse(
    Guid Id,
    Guid ProductId,
    string ProductName,
    string Sku,
    int Quantity,
    decimal UnitPrice,
    decimal Subtotal
);

public sealed record OrderPaymentSummaryResponse(
    Guid Id,
    string Method,
    decimal Amount,
    string Status,
    string? TransactionRef,
    DateTime? PaidAt
);

public sealed record OrderShippingAddressResponse(
    Guid Id,
    string? Label,
    string Line1,
    string? Line2,
    string City,
    string? State,
    string? PostalCode,
    string Country
);

public sealed record OrderResponse(
    Guid Id,
    Guid UserId,
    string Status,
    decimal TotalAmount,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    OrderShippingAddressResponse? ShippingAddress,
    IReadOnlyList<OrderItemSummaryResponse> Items,
    IReadOnlyList<OrderPaymentSummaryResponse> Payments
);
