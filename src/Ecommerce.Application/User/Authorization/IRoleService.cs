namespace Ecommerce.Application.Services;
public record RoleResponse(Guid Id, string Name, string? Description);
public interface IRoleService
{
    Task AssignRoleAsync(Guid actorId, Guid userId, string roleName, CancellationToken ct = default);
    Task<IReadOnlyList<RoleResponse>> GetAllAsync(CancellationToken ct = default);
}
