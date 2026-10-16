namespace Ecommerce.Application.Services;
public interface IRoleService
{
    Task AssignRoleAsync(Guid actorId, Guid userId, string roleName, CancellationToken ct = default);
}
