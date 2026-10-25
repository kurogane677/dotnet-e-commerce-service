using Ecommerce.Domain.Entities.Transactions;
using Ecommerce.Domain.Entities.User;
namespace Ecommerce.Application.Repositories;
internal interface IMembershipRepository
{
    Task<UserMemberships?> GetCurrentAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<MembershipTiers>> ListActiveTiersAsync(CancellationToken ct = default);
    Task<IReadOnlyList<UserMemberships>> ListAsync(CancellationToken ct = default);
    Task<MembershipTiers?> GetTierAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(UserMemberships membership, CancellationToken ct = default);

    Task<MembershipPayments?> GetPaymentAsync(Guid paymentId, CancellationToken ct = default);
    Task AddPaymentAsync(MembershipPayments payment, CancellationToken ct = default);
    Task<Users?> GetUserByIdAsync(Guid userId, CancellationToken ct = default);
}
