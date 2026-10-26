using System.Security.Claims;
using Ecommerce.Application.Membership;
using Ecommerce.Application.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace Ecommerce.Api.Controllers;
[ApiController, Route("api/user/membership")]
public sealed class MembershipController(IMembershipService service, IPaymentService paymentService) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("sub")?.Value ?? throw new UnauthorizedAccessException());

    [HttpGet, Authorize]
    public async Task<IActionResult> Get(CancellationToken ct) => (await service.GetCurrentAsync(UserId, ct)) is { } result ? Ok(result) : NoContent();

    [HttpGet("all"), Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> GetAll(CancellationToken ct) => Ok(await service.GetAllAsync(ct));

    [HttpGet("tiers"), Authorize]
    public async Task<IActionResult> GetActiveTiers(CancellationToken ct) => Ok(await service.GetActiveTiersAsync(ct));

    [HttpPost, Authorize]
    public async Task<IActionResult> Activate(ActivateMembershipRequest request, CancellationToken ct) => Ok(await service.ActivateAsync(UserId, request, ct));

    [HttpPost("pay"), Authorize]
    public async Task<IActionResult> InitiatePayment([FromBody] ActivateMembershipRequest request, CancellationToken ct) =>
        Ok(await service.InitiatePaymentAsync(UserId, request, ct));

    [HttpPost("recurring"), Authorize]
    public async Task<IActionResult> InitiateRecurringPayment([FromBody] ActivateMembershipRequest request, CancellationToken ct)
    {
        var current = await service.GetCurrentAsync(UserId, ct);
        if (current is null)
        {
            return BadRequest(new { message = "No active membership found to renew" });
        }

        return Ok(await service.InitiatePaymentAsync(UserId, request, ct));
    }

    [HttpPost("webhook")]
    [HttpPost("midtrans/webhook")]
    [AllowAnonymous]
    public async Task<IActionResult> Webhook([FromBody] MidtransNotificationDto notification, CancellationToken ct)
    {
        // Older notification URL; same verification and handlers as /api/payments/midtrans/webhook
        await paymentService.HandleWebhookNotificationAsync(notification, ct);
        return Ok(new { message = "Membership webhook processed successfully" });
    }

    [HttpPost("suspend"), Authorize]
    public async Task<IActionResult> Suspend(CancellationToken ct) { await service.SuspendAsync(UserId, ct); return NoContent(); }
}
