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
    IPaymentGateway paymentGateway,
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

        // Midtrans keeps one transaction per order_id, so an unfinished payment reopens its Snap page
        // instead of asking for a new token (which Midtrans refuses once a method such as a virtual
        // account was chosen). Snap tokens last 24 hours.
        var reusable = existingPayment is not null &&
            string.Equals(existingPayment.Status, STATUS.PENDING.ToString(), StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(existingPayment.TransactionRef) &&
            (existingPayment.UpdatedAt ?? existingPayment.CreatedAt) > DateTime.UtcNow.AddHours(-23);
        if (reusable)
        {
            return ToResponse(existingPayment!, existingPayment!.TransactionRef, paymentGateway.GetRedirectUrl(existingPayment.TransactionRef!));
        }

        // Midtrans takes whole rupiah only ("must not contain cent for currency IDR") and requires
        // gross_amount to equal the sum of item_details, so each unit price is rounded first and
        // the amount charged is summed from those lines rather than rounded from the cents total
        var items = order.Items.Select(item => new PaymentItemDetail(
            Id: item.ProductId.ToString(),
            Price: Math.Round(item.UnitPrice, MidpointRounding.AwayFromZero),
            Quantity: item.Quantity,
            Name: item.Product?.Name ?? "Product Item"
        )).ToList();

        var grossAmount = items.Sum(item => item.Price * item.Quantity);

        var customerName = order.User?.FullName ?? "Customer";
        var customerEmail = order.User?.Email ?? "customer@example.com";

        var gatewayResult = await paymentGateway.CreateSnapTransactionAsync(new PaymentTransactionRequest(
            OrderId: order.Id,
            GrossAmount: grossAmount,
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
                Amount = grossAmount,
                Status = STATUS.PENDING.ToString(),
                TransactionRef = gatewayResult.Token,
                CreatedAt = DateTime.UtcNow
            };
            await paymentRepository.AddPaymentAsync(existingPayment, ct);
        }
        else
        {
            existingPayment.TransactionRef = gatewayResult.Token;
            existingPayment.Amount = grossAmount;
            existingPayment.UpdatedAt = DateTime.UtcNow;
            existingPayment.Method = string.IsNullOrWhiteSpace(request.Method) ? "midtrans" : request.Method;
        }

        await unitOfWork.SaveChangesAsync(ct);

        return ToResponse(existingPayment, gatewayResult.Token, gatewayResult.RedirectUrl);
    }

    private static PaymentResponse ToResponse(PaymentEntity payment, string? snapToken, string? redirectUrl) => new(
        Id: payment.Id,
        OrderId: payment.OrderId,
        Method: payment.Method,
        Amount: payment.Amount,
        Status: payment.Status,
        SnapToken: snapToken,
        RedirectUrl: redirectUrl,
        TransactionRef: payment.TransactionRef,
        PaidAt: payment.PaidAt,
        CreatedAt: payment.CreatedAt
    );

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

    // Midtrans' HTTP notification. Only a valid signature (SHA-512 of order_id, status_code,
    // gross_amount and the server key) is trusted. Returns false for an order_id that isn't ours,
    // e.g. the dashboard's test notification.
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

        return false;
    }

    // The browser coming back from Snap. Its query string is only a hint anyone can type, so the
    // transaction is looked up with Midtrans and that answer goes through the webhook path. This
    // also settles payments when the webhook can't reach the server (local development).
    public async Task<string?> HandleCallbackNotificationAsync(string orderId, CancellationToken ct = default)
    {
        if (!Guid.TryParse(orderId, out _))
        {
            throw new ArgumentException("Invalid order_id");
        }

        var status = await paymentGateway.GetTransactionStatusAsync(orderId, ct);
        if (status is null)
        {
            return null;
        }

        await HandleWebhookNotificationAsync(new MidtransNotificationDto(
            OrderId: status.OrderId,
            StatusCode: status.StatusCode,
            GrossAmount: status.GrossAmount,
            SignatureKey: status.SignatureKey,
            TransactionStatus: status.TransactionStatus,
            FraudStatus: status.FraudStatus,
            TransactionId: status.TransactionId,
            PaymentType: status.PaymentType
        ), ct);
        return status.TransactionStatus;
    }
}
