using System.Security.Claims;
using Ecommerce.Application.Order;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce.Api.Order;

[ApiController]
[Route("api/orders")]
[Authorize]
public sealed class OrdersController(IOrderService orderService) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? User.FindFirst("sub")?.Value
        ?? throw new UnauthorizedAccessException());

    private bool IsAdmin => User.IsInRole("ADMIN");

    [HttpGet]
    public async Task<IActionResult> GetUserOrders([FromQuery] string? status, CancellationToken ct)
    {
        var orders = await orderService.GetUserOrdersAsync(UserId, status, ct);
        return Ok(orders);
    }

    [HttpGet("all")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> GetAllOrders([FromQuery] string? status, CancellationToken ct)
    {
        var orders = await orderService.GetAllOrdersAsync(status, ct);
        return Ok(orders);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetOrderById(Guid id, CancellationToken ct)
    {
        var order = await orderService.GetOrderByIdAsync(id, UserId, IsAdmin, ct);
        return Ok(order);
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> CancelOrder(Guid id, CancellationToken ct)
    {
        var order = await orderService.CancelOrderAsync(id, UserId, IsAdmin, ct);
        return Ok(order);
    }
}
