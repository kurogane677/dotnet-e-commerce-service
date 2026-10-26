using Ecommerce.Application.Membership;
using Ecommerce.Application.Repositories;
using Ecommerce.Domain.Entities.Transactions;
using Ecommerce.Domain.Entities.User;

namespace Ecommerce.Application.Payments;

internal sealed class MembershipPaymentWebhookHandler(
    IMembershipRepository membershipRepository,
    IUnitOfWork unitOfWork) : IPaymentWebhookHandler
{
    public async Task<bool> CanHandleAsync(MidtransNotificationDto notification, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(notification.OrderId)) return false;

        if (Guid.TryParse(notification.OrderId, out var paymentId))
        {
            var payment = await membershipRepository.GetPaymentAsync(paymentId, ct);
            if (payment != null) return true;
        }

        return false;
    }

    public async Task<bool> HandleAsync(MidtransNotificationDto notification, CancellationToken ct = default)
    {
        if (!Guid.TryParse(notification.OrderId, out var paymentId))
        {
            throw new ArgumentException("Invalid paymentId format in webhook");
        }

        var payment = await membershipRepository.GetPaymentAsync(paymentId, ct)
            ?? throw new KeyNotFoundException($"Membership payment with id {paymentId} not found");

        var transactionStatus = notification.TransactionStatus?.ToLowerInvariant();
        var fraudStatus = notification.FraudStatus?.ToLowerInvariant();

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

        if (transactionStatus == "settlement" || (transactionStatus == "capture" && fraudStatus == "accept"))
        {
            payment.Status = "PAID";
            payment.PaidAt = DateTime.UtcNow;
            if (!string.IsNullOrWhiteSpace(notification.TransactionId)) payment.TransactionRef = notification.TransactionId;
            if (!string.IsNullOrWhiteSpace(notification.PaymentType)) payment.Method = notification.PaymentType;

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
            payment.Status = "CANCELLED";
        }
        else if (transactionStatus == "pending")
        {
            payment.Status = "PENDING";
        }

        await unitOfWork.SaveChangesAsync(ct);
        return true;
    }
}
