using Ecommerce.Application.Payments;
using Ecommerce.Application.Repositories;
using Ecommerce.Domain.Entities.User;
namespace Ecommerce.Application.Membership;
public sealed record MembershipTierResponse(Guid Id, string Name, string? Description, int Rank, decimal MonthlyPrice, string? BenefitsJson, bool IsActive);
public interface IMembershipService
{
    Task<MembershipResponse?> GetCurrentAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<MembershipResponse>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<MembershipTierResponse>> GetActiveTiersAsync(CancellationToken ct = default);
    Task<MembershipResponse> ActivateAsync(Guid userId, ActivateMembershipRequest request, CancellationToken ct = default);
    Task SuspendAsync(Guid userId, CancellationToken ct = default);

    Task<MembershipPaymentResponse> InitiatePaymentAsync(Guid userId, ActivateMembershipRequest request, CancellationToken ct = default);
    Task<bool> HandleWebhookNotificationAsync(MidtransNotificationDto notification, CancellationToken ct = default);
}