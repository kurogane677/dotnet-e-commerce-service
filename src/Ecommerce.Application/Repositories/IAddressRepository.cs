using Ecommerce.Domain.Entities.User;
namespace Ecommerce.Application.Repositories;
internal interface IAddressRepository
{
    Task<IReadOnlyList<Ecommerce.Domain.Entities.User.Addresses>> GetAsync(Guid userId, CancellationToken ct = default);
    Task<Ecommerce.Domain.Entities.User.Addresses?> FindAsync(Guid userId, Guid id, CancellationToken ct = default);
    Task AddAsync(Ecommerce.Domain.Entities.User.Addresses address, CancellationToken ct = default);
    void Delete(Ecommerce.Domain.Entities.User.Addresses address);
}
