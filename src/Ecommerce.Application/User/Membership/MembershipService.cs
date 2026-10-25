using Ecommerce.Application.Common.Payment;
using Ecommerce.Application.Payments;
using Ecommerce.Application.Repositories;
using Ecommerce.Domain.Entities.Transactions;
using Ecommerce.Domain.Entities.User;
namespace Ecommerce.Application.Membership;
internal sealed class MembershipService(
    IMembershipRepository repository,
    IUnitOfWork unitOfWork,
    IPaymentGateway paymentGateway) : IMembershipService
{
    public async Task<MembershipResponse?> GetCurrentAsync(Guid userId, CancellationToken ct = default)
    {
        var membership = await repository.GetCurrentAsync(userId, ct); if (membership is null) return null;
        if (membership.ExpiresAt is not null && membership.ExpiresAt <= DateTime.UtcNow && membership.Status == "ACTIVE") { membership.Status = "EXPIRED"; await unitOfWork.SaveChangesAsync(ct); }
        return Map(membership);
    }
    public async Task<IReadOnlyList<MembershipResponse>> GetAllAsync(CancellationToken ct = default)
    {
        var memberships = await repository.ListAsync(ct);
        return memberships.Select(Map).ToList();
    }
    public async Task<IReadOnlyList<MembershipTierResponse>> GetActiveTiersAsync(CancellationToken ct = default)
    {
        var tiers = await repository.ListActiveTiersAsync(ct);
        return tiers.Select(x => new MembershipTierResponse(x.Id, x.Name, x.Description, x.Rank, x.MonthlyPrice, x.BenefitsJson, x.IsActive)).ToList();
    }
    public async Task<MembershipResponse> ActivateAsync(Guid userId, ActivateMembershipRequest request, CancellationToken ct = default)
    {
        var tier = await repository.GetTierAsync(request.TierId, ct) ?? throw new KeyNotFoundException("Membership tier not found");
        if (!tier.IsActive) throw new ArgumentException("Membership tier is inactive");
        var current = await repository.GetCurrentAsync(userId, ct);
        if (current is not null && current.Status == "ACTIVE" && current.ExpiresAt > DateTime.UtcNow && current.MembershipTier.Rank >= tier.Rank) throw new ArgumentException("Current membership is equal or higher");
        if (current is not null) current.Status = "EXPIRED";
        var membership = new UserMemberships { UserId = userId, MembershipTierId = tier.Id, MembershipTier = tier, Status = "ACTIVE", StartedAt = DateTime.UtcNow, ExpiresAt = DateTime.UtcNow.AddMonths(1) };
        await repository.AddAsync(membership, ct); await unitOfWork.SaveChangesAsync(ct); return Map(membership);
    }
    public async Task SuspendAsync(Guid userId, CancellationToken ct = default)
    {
        var current = await repository.GetCurrentAsync(userId, ct) ?? throw new KeyNotFoundException("Membership not found"); current.Status = "SUSPENDED"; current.SuspendedAt = DateTime.UtcNow; await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<MembershipPaymentResponse> InitiatePaymentAsync(Guid userId, ActivateMembershipRequest request, CancellationToken ct = default)
    {
        var tier = await repository.GetTierAsync(request.TierId, ct) ?? throw new KeyNotFoundException("Membership tier not found");
        if (!tier.IsActive) throw new ArgumentException("Membership tier is inactive");
        if (tier.MonthlyPrice <= 0) throw new ArgumentException("Free tiers do not require payment");

        var current = await repository.GetCurrentAsync(userId, ct);
        if (current is not null && current.Status == "ACTIVE" && current.ExpiresAt > DateTime.UtcNow && current.MembershipTier.Rank >= tier.Rank)
            throw new ArgumentException("Current membership is equal or higher");

        var user = await repository.GetUserByIdAsync(userId, ct) ?? throw new KeyNotFoundException("User not found");

        var paymentId = Guid.NewGuid();
        var snapResult = await paymentGateway.CreateSnapTransactionAsync(new PaymentTransactionRequest(
            OrderId: paymentId,
            GrossAmount: tier.MonthlyPrice,
            CustomerFirstName: user.FullName ?? "Customer",
            CustomerEmail: user.Email ?? "customer@example.com",
            Items: [new PaymentItemDetail(tier.Id.ToString(), tier.MonthlyPrice, 1, tier.Name)]
        ), ct);

        var payment = new MembershipPayments
        {
            Id = paymentId,
            UserId = userId,
            MembershipTierId = tier.Id,
            Amount = tier.MonthlyPrice,
            Method = "midtrans",
            Status = "PENDING",
            TransactionRef = snapResult.Token,
            CreatedAt = DateTime.UtcNow
        };

        await repository.AddPaymentAsync(payment, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return new MembershipPaymentResponse(
            PaymentId: payment.Id,
            TierId: tier.Id,
            TierName: tier.Name,
            Amount: payment.Amount,
            Status: payment.Status,
            SnapToken: snapResult.Token,
            RedirectUrl: snapResult.RedirectUrl,
            CreatedAt: payment.CreatedAt
        );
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

        if (!Guid.TryParse(notification.OrderId, out var paymentId))
        {
            throw new ArgumentException("Invalid paymentId format in webhook");
        }

        var payment = await repository.GetPaymentAsync(paymentId, ct)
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

            // Activate user membership
            var tier = payment.MembershipTier ?? await repository.GetTierAsync(payment.MembershipTierId, ct)
                ?? throw new KeyNotFoundException("Tier not found");

            var current = await repository.GetCurrentAsync(payment.UserId, ct);
            if (current is not null) current.Status = "EXPIRED";

            var membership = new UserMemberships
            {
                UserId = payment.UserId,
                MembershipTierId = tier.Id,
                MembershipTier = tier,
                Status = "ACTIVE",
                StartedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMonths(1)
            };
            await repository.AddAsync(membership, ct);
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

    private static MembershipResponse Map(UserMemberships x) => new(x.Id, x.MembershipTier.Name, x.MembershipTier.Rank, x.Status, x.StartedAt, x.ExpiresAt, x.MembershipTier.BenefitsJson);
}
