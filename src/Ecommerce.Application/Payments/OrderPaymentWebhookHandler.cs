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

        var payment = await paymentRepository.FindPaymentByOrderIdAsync(orderId, ct);
        if (payment == null)
        {
            payment = new PaymentEntity
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                Method = notification.PaymentType ?? "midtrans",
                Amount = decimal.TryParse(notification.GrossAmount, out var parsedAmt) ? parsedAmt : order.TotalAmount,
                Status = STATUS.PENDING.ToString(),
                TransactionRef = notification.TransactionId,
                CreatedAt = DateTime.UtcNow
            };
            await paymentRepository.AddPaymentAsync(payment, ct);
        }

        var transactionStatus = notification.TransactionStatus?.ToLowerInvariant();
        var fraudStatus = notification.FraudStatus?.ToLowerInvariant();

        // Idempotency: check if already in terminal state
        if (string.Equals(order.Status, STATUS.PAID.ToString(), StringComparison.OrdinalIgnoreCase) &&
            (transactionStatus == "settlement" || transactionStatus == "capture"))
        {
            return true;
        }

        if (string.Equals(order.Status, STATUS.CANCELLED.ToString(), StringComparison.OrdinalIgnoreCase) &&
            (transactionStatus == "cancel" || transactionStatus == "expire" || transactionStatus == "deny"))
        {
            return true;
        }

        if (transactionStatus == "capture")
        {
            if (fraudStatus == "accept")
            {
                MarkAsPaid(order, payment, notification);
            }
        }
        else if (transactionStatus == "settlement")
        {
            MarkAsPaid(order, payment, notification);
        }
        else if (transactionStatus == "cancel" || transactionStatus == "expire" || transactionStatus == "deny")
        {
            await MarkAsCancelledAndRestoreStockAsync(order, payment, ct);
        }
        else if (transactionStatus == "pending")
        {
            payment.Status = STATUS.PENDING.ToString();
            order.Status = STATUS.PENDING.ToString();
        }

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
