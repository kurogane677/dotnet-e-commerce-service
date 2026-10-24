using System.Security.Claims;
using Ecommerce.Application.Membership;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace Ecommerce.Api.Controllers;
[ApiController, Route("api/user/membership"), Authorize]
public sealed class MembershipController(IMembershipService service) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("sub")?.Value ?? throw new UnauthorizedAccessException());
    [HttpGet] public async Task<IActionResult> Get(CancellationToken ct) => (await service.GetCurrentAsync(UserId, ct)) is { } result ? Ok(result) : NoContent();
    [HttpGet("all"), Authorize(Policy = "AdminOnly")] public async Task<IActionResult> GetAll(CancellationToken ct) => Ok(await service.GetAllAsync(ct));
    [HttpGet("tiers")] public async Task<IActionResult> GetActiveTiers(CancellationToken ct) => Ok(await service.GetActiveTiersAsync(ct));
    [HttpPost] public async Task<IActionResult> Activate(ActivateMembershipRequest request, CancellationToken ct) => Ok(await service.ActivateAsync(UserId, request, ct));
    [HttpPost("suspend")] public async Task<IActionResult> Suspend(CancellationToken ct) { await service.SuspendAsync(UserId, ct); return NoContent(); }
}
