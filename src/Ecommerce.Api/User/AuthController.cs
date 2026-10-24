using System.Net;
using System.Security.Claims;
using Ecommerce.Application.Models.Requests;
using Ecommerce.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace Ecommerce.Api.Controllers;
[Route("api/[controller]"), ApiController]
[EnableRateLimiting("perEndpoint")]
public sealed class AuthController(IAuthService service) : ControllerBase
{
    [HttpPost("register")] public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct) => Ok(await service.RegisterAsync(request, ct));
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await service.LoginAsync(request, Request.Headers["X-Device-Name"], HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent, ct);
        return Ok(result);
    }
    [HttpPost("refresh")] public async Task<IActionResult> Refresh(RefreshRequest request, CancellationToken ct) => Ok(await service.RefreshAsync(request, Request.Headers["X-Device-Name"], HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent, ct));
    [Authorize, HttpPost("logout")] public async Task<IActionResult> Logout(RevokeRequest request, CancellationToken ct) { await service.RevokeAsync(request, ct); return NoContent(); }
    [Authorize, HttpPost("logout-all")] public async Task<IActionResult> LogoutAll(CancellationToken ct) { if (!Guid.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("sub")?.Value, out var id)) return Unauthorized(); await service.RevokeAllAsync(id, ct); return NoContent(); }
}
