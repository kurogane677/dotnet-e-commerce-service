using System.Globalization;
using Ecommerce.Application.Repositories;
using Ecommerce.Domain.Commons.Enums;
using Ecommerce.Domain.Entities.Transactions;
using PaymentEntity = Ecommerce.Domain.Entities.Transactions.Payments;

namespace Ecommerce.Application.Payments;

internal sealed class OrderPaymentWebhookHandler(
    IPaymentRepository paymentRepository,
    IUnitOfWork unitOfWork) : IPaymentWebhookHandler
{
    public async Task<bool> CanHandleAsync(MidtransNotificationDto notification, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(notification.OrderId)) return false;

        // Check if OrderId matches an Order Guid
        if (Guid.TryParse(notification.OrderId, out var orderId))
        {
            var order = await paymentRepository.FindOrderWithDetailsAsync(orderId, ct);
            if (order != null) return true;
        }

        return false;
    }

    public async Task<bool> HandleAsync(MidtransNotificationDto notification, CancellationToken ct = default)
    {
        if (!Guid.TryParse(notification.OrderId, out var orderId))
        {
            throw new ArgumentException("Invalid orderId format in webhook");
        }

        var order = await paymentRepository.FindOrderWithDetailsAsync(orderId, ct)
            ?? throw new KeyNotFoundException($"Order with id {orderId} not found");

        // PAID and CANCELLED are final: a duplicate, late or out-of-order notification (e.g. a
        // pending one arriving after the settlement) is acknowledged without changing anything
        if (!string.Equals(order.Status, STATUS.PENDING.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var payment = await paymentRepository.FindPaymentByOrderIdAsync(orderId, ct);
        var expected = payment is null ? new[] { order.TotalAmount } : new[] { payment.Amount, order.TotalAmount };
        if (!MidtransStatus.AmountMatches(notification.GrossAmount, expected))
        {
            throw new ArgumentException($"Gross amount {notification.GrossAmount} doesn't match order {orderId}");
        }

        if (payment == null)
        {
            payment = new PaymentEntity
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                Method = notification.PaymentType ?? "midtrans",
                Amount = decimal.TryParse(notification.GrossAmount, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsedAmt) ? parsedAmt : order.TotalAmount,
                Status = STATUS.PENDING.ToString(),
                TransactionRef = notification.TransactionId,
                CreatedAt = DateTime.UtcNow
            };
            await paymentRepository.AddPaymentAsync(payment, ct);
        }

        if (MidtransStatus.IsPaid(notification))
        {
            MarkAsPaid(order, payment, notification);
        }
        else if (MidtransStatus.IsFailed(notification))
        {
            await MarkAsCancelledAndRestoreStockAsync(order, payment, ct);
        }
        // pending, deny and capture under fraud review leave the order waiting for payment

        await unitOfWork.SaveChangesAsync(ct);
        return true;
    }

    private static void MarkAsPaid(Orders order, PaymentEntity payment, MidtransNotificationDto notification)
    {
        payment.Status = STATUS.PAID.ToString();
        payment.PaidAt = DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(notification.TransactionId))
        {
            payment.TransactionRef = notification.TransactionId;
        }
        if (!string.IsNullOrWhiteSpace(notification.PaymentType))
        {
            payment.Method = notification.PaymentType;
        }

        order.Status = STATUS.PAID.ToString();
    }

    private async Task MarkAsCancelledAndRestoreStockAsync(Orders order, PaymentEntity payment, CancellationToken ct)
    {
        payment.Status = STATUS.CANCELLED.ToString();
        order.Status = STATUS.CANCELLED.ToString();

        foreach (var item in order.Items)
        {
            await paymentRepository.TryRestoreStockAsync(item.ProductId, item.Quantity, ct);
        }
    }
}
