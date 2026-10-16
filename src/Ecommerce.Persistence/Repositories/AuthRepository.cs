using Ecommerce.Application.Repositories;
using Ecommerce.Domain.Entities.Authorization;
using Ecommerce.Domain.Entities.User;
using Microsoft.EntityFrameworkCore;
namespace Ecommerce.Persistence.Repositories;
internal class AuthRepository(DatabaseContext context) : BaseRepository(context), IAuthRepository
{
    public async Task<Users> CreateAsync(Users user, CancellationToken ct = default) => (await Context.Users.AddAsync(user, ct)).Entity;
    public Task<Users?> FindByEmailAsync(string email, CancellationToken ct = default) => Context.Users.Include(u => u.UserRoles).ThenInclude(x => x.Role).FirstOrDefaultAsync(u => u.Email == email, ct);
    public Task<Users?> FindByUsernameAsync(string username, CancellationToken ct = default) => Context.Users.FirstOrDefaultAsync(u => u.Username == username, ct);
    public Task<bool> ExistsByEmailAsync(string email, CancellationToken ct = default) => Context.Users.AnyAsync(u => u.Email == email, ct);
    public Task<bool> ExistsByUsernameAsync(string username, CancellationToken ct = default) => Context.Users.AnyAsync(u => u.Username == username, ct);
    public Task<Roles?> FindRoleByNameAsync(string name, CancellationToken ct = default) => Context.Roles.FirstOrDefaultAsync(x => x.Name == name, ct);
    public Task<RefreshTokens?> FindRefreshTokenAsync(string hash, CancellationToken ct = default) => Context.RefreshTokens.Include(x => x.User).ThenInclude(x => x.UserRoles).ThenInclude(x => x.Role).FirstOrDefaultAsync(x => x.TokenHash == hash, ct);
    public async Task AddRefreshTokenAsync(RefreshTokens token, CancellationToken ct = default) => await Context.RefreshTokens.AddAsync(token, ct);
    public async Task AddBlacklistAsync(TokenBlackLists token, CancellationToken ct = default) => await Context.TokenBlacklists.AddAsync(token, ct);
    public Task<List<RefreshTokens>> GetActiveRefreshTokensAsync(Guid userId, CancellationToken ct = default) => Context.RefreshTokens.Where(x => x.UserId == userId && x.RevokedAt == null && x.ExpiresAt > DateTime.UtcNow).ToListAsync(ct);
}
