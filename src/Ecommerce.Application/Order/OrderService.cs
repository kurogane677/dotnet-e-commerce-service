using Ecommerce.Application.Repositories;
using Ecommerce.Common.Errors;
using Ecommerce.Domain.Commons.Enums;
using Ecommerce.Domain.Entities.Transactions;

namespace Ecommerce.Application.Order;

internal sealed class OrderService(
    IOrderRepository orderRepository,
    IUnitOfWork unitOfWork) : IOrderService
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

    public async Task<OrderResponse> CancelOrderAsync(Guid orderId, Guid userId, bool isAdmin, CancellationToken ct = default)
    {
        var order = await orderRepository.FindOrderWithDetailsForUpdateAsync(orderId, ct);
        if (order is null)
        {
            throw new KeyNotFoundException("Order not found");
        }

        if (!isAdmin && order.UserId != userId)
        {
            throw new ForbiddenException("You do not have permission to cancel this order");
        }

        if (!string.Equals(order.Status, STATUS.PENDING.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            throw new ConflictException($"Order cannot be cancelled because it is in '{order.Status}' status");
        }

        await CancelOrderInternalAsync(order, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return MapToResponse(order);
    }

    public async Task<int> CancelExpiredOrdersAsync(TimeSpan ttl, int limit = 50, CancellationToken ct = default)
    {
        var expiredBefore = DateTime.UtcNow - ttl;
        var expiredOrders = await orderRepository.GetExpiredPendingOrdersAsync(expiredBefore, limit, ct);

        var cancelledCount = 0;
        foreach (var order in expiredOrders)
        {
            if (!string.Equals(order.Status, STATUS.PENDING.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            await CancelOrderInternalAsync(order, ct);
            cancelledCount++;
        }

        if (cancelledCount > 0)
        {
            await unitOfWork.SaveChangesAsync(ct);
        }

        return cancelledCount;
    }

    private async Task CancelOrderInternalAsync(Orders order, CancellationToken ct)
    {
        order.Status = STATUS.CANCELLED.ToString();
        order.UpdatedAt = DateTime.UtcNow;

        foreach (var payment in order.Payments)
        {
            if (string.Equals(payment.Status, STATUS.PENDING.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                payment.Status = STATUS.CANCELLED.ToString();
                payment.UpdatedAt = DateTime.UtcNow;
            }
        }

        foreach (var item in order.Items)
        {
            await orderRepository.TryRestoreStockAsync(item.ProductId, item.Quantity, ct);
        }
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
