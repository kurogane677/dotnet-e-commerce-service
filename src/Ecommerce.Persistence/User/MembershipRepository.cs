using Ecommerce.Application.Repositories;
using Ecommerce.Domain.Entities.Transactions;
using Ecommerce.Domain.Entities.User;
using Microsoft.EntityFrameworkCore;
namespace Ecommerce.Persistence.Repositories;
internal sealed class MembershipRepository(DatabaseContext context) : IMembershipRepository
{
    public Task<UserMemberships?> GetCurrentAsync(Guid userId, CancellationToken ct = default) => context.UserMemberships.Include(x => x.MembershipTier).Where(x => x.UserId == userId).OrderByDescending(x => x.StartedAt).FirstOrDefaultAsync(ct);
    public async Task<IReadOnlyList<MembershipTiers>> ListActiveTiersAsync(CancellationToken ct = default) => await context.MembershipTiers.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Rank).ToListAsync(ct);
    public async Task<IReadOnlyList<UserMemberships>> ListAsync(CancellationToken ct = default) => await context.UserMemberships.Include(x => x.MembershipTier).AsNoTracking().OrderByDescending(x => x.StartedAt).ToListAsync(ct);
    public Task<MembershipTiers?> GetTierAsync(Guid id, CancellationToken ct = default) => context.MembershipTiers.FirstOrDefaultAsync(x => x.Id == id, ct);
    public async Task AddAsync(UserMemberships membership, CancellationToken ct = default) => await context.UserMemberships.AddAsync(membership, ct);

    public Task<MembershipPayments?> GetPaymentAsync(Guid paymentId, CancellationToken ct = default) =>
        context.MembershipPayments.Include(x => x.MembershipTier).Include(x => x.User).FirstOrDefaultAsync(x => x.Id == paymentId, ct);
    public async Task AddPaymentAsync(MembershipPayments payment, CancellationToken ct = default) =>
        await context.MembershipPayments.AddAsync(payment, ct);
    public Task<Users?> GetUserByIdAsync(Guid userId, CancellationToken ct = default) =>
        context.Users.FirstOrDefaultAsync(x => x.Id == userId, ct);
}
