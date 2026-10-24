namespace Ecommerce.Application.Membership;
public interface IMembershipService
{
    Task<MembershipResponse?> GetCurrentAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<MembershipResponse>> GetAllAsync(CancellationToken ct = default);
    Task<MembershipResponse> ActivateAsync(Guid userId, ActivateMembershipRequest request, CancellationToken ct = default);
    Task SuspendAsync(Guid userId, CancellationToken ct = default);
}
