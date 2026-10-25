using System.Security.Claims;
using Ecommerce.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace Ecommerce.Api.Controllers;
[ApiController, Route("api/user/roles"), Authorize(Policy = "AdminOnly")]
public sealed class RoleController(IRoleService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct) => Ok(await service.GetAllAsync(ct));

    [HttpPost("users/{userId:guid}")]
    public async Task<IActionResult> Assign(Guid userId, [FromQuery] string role, CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("sub")?.Value, out var actorId)) return Unauthorized();
        await service.AssignRoleAsync(actorId, userId, role, ct); return NoContent();
    }
}
