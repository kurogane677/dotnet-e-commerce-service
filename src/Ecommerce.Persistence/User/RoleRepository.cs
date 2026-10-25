using Ecommerce.Application.Repositories;
using Ecommerce.Domain.Entities.User;
using Microsoft.EntityFrameworkCore;
namespace Ecommerce.Persistence.Repositories;
internal sealed class RoleRepository(DatabaseContext context) : IRoleRepository
{
    public Task<Roles?> FindByNameAsync(string name, CancellationToken ct = default) => context.Roles.FirstOrDefaultAsync(x => x.Name == name, ct);
    public Task<Users?> FindUserWithRolesAsync(Guid id, CancellationToken ct = default) => context.Users.Include(x => x.UserRoles).ThenInclude(x => x.Role).FirstOrDefaultAsync(x => x.Id == id, ct);
    public async Task<IReadOnlyList<Roles>> ListAsync(CancellationToken ct = default) => await context.Roles.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct);
}
