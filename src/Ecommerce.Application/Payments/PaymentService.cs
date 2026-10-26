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
}
