using Ecommerce.Domain.Entities.User;

namespace Ecommerce.Application.Repositories;

internal interface IAuthRepository
{
    Task<Users> CreateAsync(Users user, CancellationToken cancellationToken = default);
    Task<Users?> FindByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<Users?> FindByUsernameAsync(string username, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<bool> ExistsByUsernameAsync(string username, CancellationToken cancellationToken = default);
}
