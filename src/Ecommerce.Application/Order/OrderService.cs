using Ecommerce.Application.Repositories;
using Ecommerce.Common.Errors;
using Ecommerce.Domain.Entities.Transactions;

namespace Ecommerce.Application.Order;

internal sealed class OrderService(IOrderRepository orderRepository) : IOrderService
{
    public async Task<IReadOnlyList<OrderResponse>> GetUserOrdersAsync(Guid userId, string? status = null, CancellationToken ct = default)
    {
        var orders = await orderRepository.GetOrdersByUserIdAsync(userId, status, ct);
        return orders.Select(MapToResponse).ToList();
    }

    public async Task<OrderResponse> GetOrderByIdAsync(Guid orderId, Guid userId, bool isAdmin, CancellationToken ct = default)
    {
        var order = await orderRepository.GetOrderByIdAsync(orderId, ct);
        if (order is null)
        {
            throw new KeyNotFoundException("Order not found");
        }

        if (!isAdmin && order.UserId != userId)
        {
            throw new ForbiddenException("You do not have permission to view this order");
        }

        return MapToResponse(order);
    }

    public async Task<IReadOnlyList<OrderResponse>> GetAllOrdersAsync(string? status = null, CancellationToken ct = default)
    {
        var orders = await orderRepository.GetAllOrdersAsync(status, ct);
        return orders.Select(MapToResponse).ToList();
    }

    private static OrderResponse MapToResponse(Orders order)
    {
        return new OrderResponse(
            order.Id,
            order.UserId,
            order.Status,
            order.TotalAmount,
            order.CreatedAt,
            order.UpdatedAt,
            order.ShippingAddress is null ? null : new OrderShippingAddressResponse(
                order.ShippingAddress.Id,
                order.ShippingAddress.Label,
                order.ShippingAddress.Line1,
                order.ShippingAddress.Line2,
                order.ShippingAddress.City,
                order.ShippingAddress.State,
                order.ShippingAddress.PostalCode,
                order.ShippingAddress.Country
            ),
            order.Items.Select(i => new OrderItemSummaryResponse(
                i.Id,
                i.ProductId,
                i.Product?.Name ?? string.Empty,
                i.Product?.Sku ?? string.Empty,
                i.Quantity,
                i.UnitPrice,
                i.Quantity * i.UnitPrice
            )).ToList(),
            order.Payments.Select(p => new OrderPaymentSummaryResponse(
                p.Id,
                p.Method,
                p.Amount,
                p.Status,
                p.TransactionRef,
                p.PaidAt
            )).ToList()
        );
    }
}
