using Ecommerce.Domain.Entities.Authorization;
using Ecommerce.Domain.Entities.User;
namespace Ecommerce.Application.Repositories;
internal interface IAuthRepository
{
    Task<Users> CreateAsync(Users user, CancellationToken ct = default);
    Task<Users?> FindByEmailAsync(string email, CancellationToken ct = default);
    Task<Users?> FindByUsernameAsync(string username, CancellationToken ct = default);
    Task<bool> ExistsByEmailAsync(string email, CancellationToken ct = default);
    Task<bool> ExistsByUsernameAsync(string username, CancellationToken ct = default);
    Task<Roles?> FindRoleByNameAsync(string name, CancellationToken ct = default);
    Task<RefreshTokens?> FindRefreshTokenAsync(string hash, CancellationToken ct = default);
    Task AddRefreshTokenAsync(RefreshTokens token, CancellationToken ct = default);
    Task AddBlacklistAsync(TokenBlackLists token, CancellationToken ct = default);
    Task<List<RefreshTokens>> GetActiveRefreshTokensAsync(Guid userId, CancellationToken ct = default);
}
