using System.Security.Claims;
using Ecommerce.Application.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce.Api.Payments;

[ApiController]
public class PaymentsController(IPaymentService paymentService) : ControllerBase
{
    [HttpPost("api/orders/{orderId:guid}/payments")]
    [Authorize]
    public async Task<IActionResult> InitiateOrderPayment(
        [FromRoute] Guid orderId,
        [FromBody] InitiatePaymentRequest request,
        CancellationToken ct)
    {
        var (actorId, actorRole) = GetActorInfo();
        var result = await paymentService.InitiateOrderPaymentAsync(actorId, actorRole, orderId, request, ct);
        return Ok(result);
    }

    [HttpGet("api/orders/{orderId:guid}/payments")]
    [Authorize]
    public async Task<IActionResult> GetOrderPayments(
        [FromRoute] Guid orderId,
        CancellationToken ct)
    {
        var (actorId, actorRole) = GetActorInfo();
        var result = await paymentService.GetOrderPaymentsAsync(actorId, actorRole, orderId, ct);
        return Ok(result);
    }

    [HttpPost("api/payments/webhook")]
    [HttpPost("api/payments/midtrans/webhook")]
    [AllowAnonymous]
    public async Task<IActionResult> HandleMidtransWebhook(
        [FromBody] MidtransNotificationDto notification,
        CancellationToken ct)
    {
        await paymentService.HandleWebhookNotificationAsync(notification, ct);
        return Ok(new { message = "Webhook processed successfully" });
    }

    [HttpGet("api/payments/callback")]
    [AllowAnonymous]
    public async Task<IActionResult> HandleMidtransCallback(
        [FromQuery(Name = "order_id")] string orderId,
        [FromQuery(Name = "status_code")] string statusCode,
        [FromQuery(Name = "transaction_status")] string transactionStatus,
        CancellationToken ct)
    {
        await paymentService.HandleCallbackNotificationAsync(Guid.Parse(orderId), statusCode, transactionStatus, ct);
        return Ok(new
        {
            message = "Midtrans frontend redirect callback received",
            orderId,
            statusCode,
            transactionStatus
        });
    }

    private (Guid ActorId, string Role) GetActorInfo()
    {
        var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(idClaim, out var actorId))
        {
            throw new UnauthorizedAccessException("Invalid or missing user identity");
        }

        var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        return (actorId, role);
    }
}
