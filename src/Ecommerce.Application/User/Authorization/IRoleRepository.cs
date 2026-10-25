using Ecommerce.Domain.Entities.User;
namespace Ecommerce.Application.Repositories;
internal interface IRoleRepository
{
    Task<Roles?> FindByNameAsync(string name, CancellationToken ct = default);
    Task<Users?> FindUserWithRolesAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Roles>> ListAsync(CancellationToken ct = default);
}
