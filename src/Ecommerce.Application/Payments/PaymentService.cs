using Ecommerce.Application.Common.Payment;
using Ecommerce.Application.Repositories;
using Ecommerce.Common.Errors;
using Ecommerce.Domain.Commons.Enums;
using Ecommerce.Domain.Entities.Transactions;
using PaymentEntity = Ecommerce.Domain.Entities.Transactions.Payments;

namespace Ecommerce.Application.Payments;

internal sealed class PaymentService(
    IPaymentRepository paymentRepository,
    IUnitOfWork unitOfWork,
    IPaymentGateway paymentGateway) : IPaymentService
{
    public async Task<PaymentResponse> InitiateOrderPaymentAsync(
        Guid actorId,
        string actorRole,
        Guid orderId,
        InitiatePaymentRequest request,
        CancellationToken ct = default)
    {
        var order = await paymentRepository.FindOrderWithDetailsAsync(orderId, ct)
            ?? throw new KeyNotFoundException($"Order with id {orderId} not found");

        if (order.UserId != actorId && !string.Equals(actorRole, "ADMIN", StringComparison.OrdinalIgnoreCase))
        {
            throw new ForbiddenException("You are not allowed to initiate payment for this order");
        }

        if (!string.Equals(order.Status, STATUS.PENDING.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"Cannot pay order with status '{order.Status}'. Only PENDING orders can be paid.");
        }

        // Check if there is already a payment record
        var existingPayment = await paymentRepository.FindPaymentByOrderIdAsync(orderId, ct);
        if (existingPayment != null && string.Equals(existingPayment.Status, STATUS.PAID.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Order has already been paid.");
        }

        var items = order.Items.Select(item => new PaymentItemDetail(
            Id: item.ProductId.ToString(),
            Price: item.UnitPrice,
            Quantity: item.Quantity,
            Name: item.Product?.Name ?? "Product Item"
        )).ToList();

        var customerName = order.User?.FullName ?? "Customer";
        var customerEmail = order.User?.Email ?? "customer@example.com";

        var gatewayResult = await paymentGateway.CreateSnapTransactionAsync(new PaymentTransactionRequest(
            OrderId: order.Id,
            GrossAmount: order.TotalAmount,
            CustomerFirstName: customerName,
            CustomerEmail: customerEmail,
            Items: items
        ), ct);

        if (existingPayment == null)
        {
            existingPayment = new PaymentEntity
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                Method = string.IsNullOrWhiteSpace(request.Method) ? "midtrans" : request.Method,
                Amount = order.TotalAmount,
                Status = STATUS.PENDING.ToString(),
                TransactionRef = gatewayResult.Token,
                CreatedAt = DateTime.UtcNow
            };
            await paymentRepository.AddPaymentAsync(existingPayment, ct);
        }
        else
        {
            existingPayment.TransactionRef = gatewayResult.Token;
            existingPayment.Method = string.IsNullOrWhiteSpace(request.Method) ? "midtrans" : request.Method;
        }

        await unitOfWork.SaveChangesAsync(ct);

        return new PaymentResponse(
            Id: existingPayment.Id,
            OrderId: existingPayment.OrderId,
            Method: existingPayment.Method,
            Amount: existingPayment.Amount,
            Status: existingPayment.Status,
            SnapToken: gatewayResult.Token,
            RedirectUrl: gatewayResult.RedirectUrl,
            TransactionRef: existingPayment.TransactionRef,
            PaidAt: existingPayment.PaidAt,
            CreatedAt: existingPayment.CreatedAt
        );
    }

    public async Task<IReadOnlyList<PaymentResponse>> GetOrderPaymentsAsync(
        Guid actorId,
        string actorRole,
        Guid orderId,
        CancellationToken ct = default)
    {
        var order = await paymentRepository.FindOrderWithDetailsAsync(orderId, ct)
            ?? throw new KeyNotFoundException($"Order with id {orderId} not found");

        if (order.UserId != actorId && !string.Equals(actorRole, "ADMIN", StringComparison.OrdinalIgnoreCase))
        {
            throw new ForbiddenException("You are not allowed to view payments for this order");
        }

        var payments = await paymentRepository.GetPaymentsByOrderIdAsync(orderId, ct);
        return payments.Select(p => new PaymentResponse(
            Id: p.Id,
            OrderId: p.OrderId,
            Method: p.Method,
            Amount: p.Amount,
            Status: p.Status,
            SnapToken: p.TransactionRef,
            RedirectUrl: null,
            TransactionRef: p.TransactionRef,
            PaidAt: p.PaidAt,
            CreatedAt: p.CreatedAt
        )).ToList();
    }

    public async Task<bool> HandleWebhookNotificationAsync(MidtransNotificationDto notification, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(notification.OrderId) ||
            string.IsNullOrWhiteSpace(notification.StatusCode) ||
            string.IsNullOrWhiteSpace(notification.GrossAmount) ||
            string.IsNullOrWhiteSpace(notification.SignatureKey))
        {
            throw new ArgumentException("Missing required webhook notification fields");
        }

        var isValidSignature = paymentGateway.VerifySignature(
            notification.OrderId,
            notification.StatusCode,
            notification.GrossAmount,
            notification.SignatureKey
        );

        if (!isValidSignature)
        {
            throw new UnauthorizedAccessException("Invalid Midtrans webhook signature.");
        }

        if (!Guid.TryParse(notification.OrderId, out var orderId))
        {
            throw new ArgumentException("Invalid orderId format in webhook");
        }

        var order = await paymentRepository.FindOrderWithDetailsAsync(orderId, ct);
        if (order == null)
        {
            throw new KeyNotFoundException($"Order with id {orderId} not found");
        }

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
            // Already settled idempotently
            return true;
        }

        if (string.Equals(order.Status, STATUS.CANCELLED.ToString(), StringComparison.OrdinalIgnoreCase) &&
            (transactionStatus == "cancel" || transactionStatus == "expire" || transactionStatus == "deny"))
        {
            // Already cancelled idempotently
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

        // Atomically restore product stock
        foreach (var item in order.Items)
        {
            await paymentRepository.TryRestoreStockAsync(item.ProductId, item.Quantity, ct);
        }
    }
}
