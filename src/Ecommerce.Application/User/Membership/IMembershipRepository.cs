using Ecommerce.Domain.Entities.User;
namespace Ecommerce.Application.Repositories;
internal interface IMembershipRepository
{
    Task<UserMemberships?> GetCurrentAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<MembershipTiers>> ListActiveTiersAsync(CancellationToken ct = default);
    Task<IReadOnlyList<UserMemberships>> ListAsync(CancellationToken ct = default);
    Task<MembershipTiers?> GetTierAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(UserMemberships membership, CancellationToken ct = default);
}
