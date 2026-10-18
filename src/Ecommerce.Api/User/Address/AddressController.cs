using System.Security.Claims;
using Ecommerce.Application.Addresses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace Ecommerce.Api.Controllers;
[ApiController, Route("api/me/addresses"), Authorize]
public sealed class AddressController(IAddressService service) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("sub")?.Value ?? throw new UnauthorizedAccessException());
    [HttpGet] public async Task<IActionResult> Get(CancellationToken ct) => Ok(await service.GetAsync(UserId, ct));
    [HttpPost] public async Task<IActionResult> Create(CreateAddressRequest request, CancellationToken ct) => Ok(await service.CreateAsync(UserId, request, ct));
    [HttpPut("{id:guid}")] public async Task<IActionResult> Update(Guid id, UpdateAddressRequest request, CancellationToken ct) => Ok(await service.UpdateAsync(UserId, id, request, ct));
    [HttpDelete("{id:guid}")] public async Task<IActionResult> Delete(Guid id, CancellationToken ct) { await service.DeleteAsync(UserId, id, ct); return NoContent(); }
}
