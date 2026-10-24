using System.Security.Claims;
using Ecommerce.Application.Profile;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace Ecommerce.Api.Controllers;
[ApiController, Route("api/user/current"), Authorize]
public sealed class UserProfileController(IUserProfileService service) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("sub")?.Value ?? throw new UnauthorizedAccessException());
    [HttpGet("all"), Authorize(Policy = "AdminOnly")] public async Task<IActionResult> GetAll(CancellationToken ct) => Ok(await service.GetAllAsync(ct));
    [HttpGet] public async Task<IActionResult> Get(CancellationToken ct) => Ok(await service.GetAsync(UserId, ct));
    [HttpPut] public async Task<IActionResult> Update(UpdateProfileRequest request, CancellationToken ct) => Ok(await service.UpdateAsync(UserId, request, ct));
    [HttpPut("security/password")] public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken ct) { await service.ChangePasswordAsync(UserId, request, ct); return NoContent(); }
    [HttpDelete] public async Task<IActionResult> Delete(CancellationToken ct) { await service.DeleteAsync(UserId, ct); return NoContent(); }
}
