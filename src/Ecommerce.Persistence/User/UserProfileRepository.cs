using Ecommerce.Application.Repositories;
using Ecommerce.Domain.Entities.User;
using Microsoft.EntityFrameworkCore;
namespace Ecommerce.Persistence.Repositories;
internal sealed class UserProfileRepository(DatabaseContext context) : IUserProfileRepository
{
    public Task<Users?> FindAsync(Guid id, CancellationToken ct = default) => context.Users.FirstOrDefaultAsync(x => x.Id == id, ct);
    public async Task<IReadOnlyList<Users>> ListAsync(CancellationToken ct = default) => await context.Users.AsNoTracking().OrderBy(x => x.Id).ToListAsync(ct);
    public Task<bool> EmailExistsAsync(string email, Guid exceptUserId, CancellationToken ct = default) => context.Users.AnyAsync(x => x.Email == email && x.Id != exceptUserId, ct);
    public Task<bool> UsernameExistsAsync(string username, Guid exceptUserId, CancellationToken ct = default) => context.Users.AnyAsync(x => x.Username == username && x.Id != exceptUserId, ct);
}
