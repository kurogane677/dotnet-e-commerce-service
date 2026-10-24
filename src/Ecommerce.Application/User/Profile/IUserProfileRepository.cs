using Ecommerce.Domain.Entities.User;
namespace Ecommerce.Application.Repositories;
internal interface IUserProfileRepository
{
    Task<Users?> FindAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Users>> ListAsync(CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, Guid exceptUserId, CancellationToken ct = default);
    Task<bool> UsernameExistsAsync(string username, Guid exceptUserId, CancellationToken ct = default);
}