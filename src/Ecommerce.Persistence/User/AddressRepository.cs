using Ecommerce.Application.Repositories;
using AddressEntity = Ecommerce.Domain.Entities.User.Addresses;
using Microsoft.EntityFrameworkCore;
namespace Ecommerce.Persistence.Repositories;
internal sealed class AddressRepository(DatabaseContext context) : IAddressRepository
{
    public async Task<IReadOnlyList<AddressEntity>> GetAsync(Guid userId, CancellationToken ct = default) => await context.Addresses.Where(x => x.UserId == userId).OrderByDescending(x => x.IsDefault).ThenBy(x => x.CreatedAt).ToListAsync(ct);
    public Task<AddressEntity?> FindAsync(Guid userId, Guid id, CancellationToken ct = default) => context.Addresses.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id, ct);
    public async Task AddAsync(AddressEntity address, CancellationToken ct = default) => await context.Addresses.AddAsync(address, ct);
    public void Delete(AddressEntity address) => context.Addresses.Remove(address);
}
