using Ecommerce.Application.Repositories;
using Ecommerce.Domain.Entities.User;
namespace Ecommerce.Application.Membership;
internal sealed class MembershipService(IMembershipRepository repository, IUnitOfWork unitOfWork) : IMembershipService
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
    private static MembershipResponse Map(UserMemberships x) => new(x.Id, x.MembershipTier.Name, x.MembershipTier.Rank, x.Status, x.StartedAt, x.ExpiresAt, x.MembershipTier.BenefitsJson);
}
