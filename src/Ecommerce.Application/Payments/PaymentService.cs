using Ecommerce.Application.Common.Payment;
using Ecommerce.Application.Repositories;
using Ecommerce.Common.Errors;
using Ecommerce.Domain.Commons.Enums;
using Ecommerce.Domain.Entities.Transactions;
using Ecommerce.Domain.Entities.User;
using PaymentEntity = Ecommerce.Domain.Entities.Transactions.Payments;

namespace Ecommerce.Application.Payments;

internal sealed class PaymentService(
    IPaymentRepository paymentRepository,
    IUnitOfWork unitOfWork,
    IPaymentGateway paymentGateway,
    IMembershipRepository membershipRepository,
    IEnumerable<IPaymentWebhookHandler> webhookHandlers) : IPaymentService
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

        foreach (var handler in webhookHandlers)
        {
            if (await handler.CanHandleAsync(notification, ct))
            {
                return await handler.HandleAsync(notification, ct);
            }
        }

        throw new KeyNotFoundException($"No handler found to process transaction reference '{notification.OrderId}'");
    }

    public async Task<bool> HandleCallbackNotificationAsync(Guid orderId, String statusCode, String transactionStatus, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(orderId.ToString()) ||
            string.IsNullOrWhiteSpace(statusCode) ||
            string.IsNullOrWhiteSpace(transactionStatus))
        {
            throw new ArgumentException("Missing required callback notification fields");
        }

        if(await HandleAsync(orderId, statusCode, transactionStatus, ct))
        {
            return true;
        }
        else
        {
            return await MarkAsPaidMember(orderId, statusCode, transactionStatus, ct);
        }

        throw new KeyNotFoundException($"No handler found to process transaction reference '{orderId}'");
    }

    public async Task<bool> HandleAsync(Guid orderId, String statusCode, String transactionStatus, CancellationToken ct = default)
    {

        var order = await paymentRepository.FindOrderWithDetailsAsync(orderId, ct) ?? null;
        if (order == null) return false;

        var payment = await paymentRepository.FindPaymentByOrderIdAsync(orderId, ct) ?? throw new KeyNotFoundException($"Payment not found for order '{orderId}'");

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

        if (transactionStatus == "capture" || transactionStatus == "settlement")
        {
            MarkAsPaid(order, payment);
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

    private async Task MarkAsCancelledAndRestoreStockAsync(Orders order, PaymentEntity payment, CancellationToken ct)
    {
        payment.Status = STATUS.CANCELLED.ToString();
        order.Status = STATUS.CANCELLED.ToString();

        foreach (var item in order.Items)
        {
            await paymentRepository.TryRestoreStockAsync(item.ProductId, item.Quantity, ct);
        }
    }

    private static void MarkAsPaid(Orders order, PaymentEntity payment)
    {
        payment.Status = STATUS.PAID.ToString();
        payment.PaidAt = DateTime.UtcNow;
        order.Status = STATUS.PAID.ToString();
    }

    private async Task<bool> MarkAsPaidMember(Guid orderId, String statusCode, String transactionStatus, CancellationToken ct)
    {

        var payment = await membershipRepository.GetPaymentAsync(orderId, ct)
            ?? throw new KeyNotFoundException($"Membership payment with id {orderId} not found");

        // Idempotency: if already paid or cancelled
        if (string.Equals(payment.Status, "PAID", StringComparison.OrdinalIgnoreCase) &&
            (transactionStatus == "settlement" || transactionStatus == "capture"))
        {
            return true;
        }

        if (string.Equals(payment.Status, "CANCELLED", StringComparison.OrdinalIgnoreCase) &&
            (transactionStatus == "cancel" || transactionStatus == "expire" || transactionStatus == "deny"))
        {
            return true;
        }

        if (transactionStatus == "settlement" || transactionStatus == "capture")
        {
            payment.Status = STATUS.PAID.ToString();
            payment.PaidAt = DateTime.UtcNow;

            // Activate or extend user membership
            var tier = payment.MembershipTier ?? await membershipRepository.GetTierAsync(payment.MembershipTierId, ct)
                ?? throw new KeyNotFoundException("Tier not found");

            var current = await membershipRepository.GetCurrentAsync(payment.UserId, ct);
            DateTime startDate = DateTime.UtcNow;
            DateTime expiresDate = DateTime.UtcNow.AddMonths(1);

            if (current is not null && current.Status == "ACTIVE" && current.ExpiresAt > DateTime.UtcNow && current.MembershipTierId == tier.Id)
            {
                // Recurring / Extension: extend from existing ExpiresAt
                expiresDate = current.ExpiresAt.Value.AddMonths(1);
                current.ExpiresAt = expiresDate;
            }
            else
            {
                if (current is not null) current.Status = "EXPIRED";

                var membership = new UserMemberships
                {
                    UserId = payment.UserId,
                    MembershipTierId = tier.Id,
                    MembershipTier = tier,
                    Status = "ACTIVE",
                    StartedAt = startDate,
                    ExpiresAt = expiresDate
                };
                await membershipRepository.AddAsync(membership, ct);
            }
        }
        else if (transactionStatus == "cancel" || transactionStatus == "expire" || transactionStatus == "deny")
        {
            payment.Status = STATUS.CANCELLED.ToString();
        }
        else if (transactionStatus == "pending")
        {
            payment.Status = STATUS.PENDING.ToString();
        }

        await unitOfWork.SaveChangesAsync(ct);
        return true;
    }
}
