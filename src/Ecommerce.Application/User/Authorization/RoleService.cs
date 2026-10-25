using Ecommerce.Application.Repositories;
using Ecommerce.Domain.Entities.User;
namespace Ecommerce.Application.Services;
internal sealed class RoleService(IRoleRepository roles, IUnitOfWork unitOfWork) : IRoleService
{
    public async Task AssignRoleAsync(Guid actorId, Guid userId, string roleName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(roleName)) throw new ArgumentException("Role is required", nameof(roleName));
        var actor = await roles.FindUserWithRolesAsync(actorId, ct) ?? throw new UnauthorizedAccessException();
        if (!actor.UserRoles.Any(x => x.Role.Name == "ADMIN")) throw new UnauthorizedAccessException("Admin role required");
        var user = await roles.FindUserWithRolesAsync(userId, ct) ?? throw new KeyNotFoundException("User not found");
        var role = await roles.FindByNameAsync(roleName.Trim().ToUpperInvariant(), ct) ?? throw new KeyNotFoundException("Role not found");
        if (!user.UserRoles.Any(x => x.RoleId == role.Id)) user.UserRoles.Add(new UserRoles { UserId = user.Id, RoleId = role.Id, Role = role });
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<RoleResponse>> GetAllAsync(CancellationToken ct = default)
    {
        var list = await roles.ListAsync(ct);
        return list.Select(x => new RoleResponse(x.Id, x.Name, x.Description)).ToList();
    }
}
