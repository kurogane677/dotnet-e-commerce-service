using Ecommerce.Application.Catalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace Ecommerce.Api.Controllers.Catalog;
[ApiController, Route("api/products")]
public sealed class ProductsController(ICatalogService service) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("sub")?.Value ?? throw new UnauthorizedAccessException());
    [HttpGet, AllowAnonymous] public async Task<IActionResult> Get([FromQuery] ProductQuery query, CancellationToken ct) => Ok(await service.GetProductsAsync(query, ct));
    [HttpGet("{id:guid}"), AllowAnonymous] public async Task<IActionResult> GetById(Guid id, CancellationToken ct) => Ok(await service.GetProductAsync(id, ct) ?? throw new KeyNotFoundException("Product not found"));
    [HttpGet("sku/{sku}"), AllowAnonymous] public async Task<IActionResult> GetBySku(string sku, CancellationToken ct) => Ok(await service.GetProductBySkuAsync(sku, ct) ?? throw new KeyNotFoundException("Product not found"));
    [HttpPost, Authorize(Policy = "SellerOrAdmin")] public async Task<IActionResult> Create(CreateProductRequest request, CancellationToken ct) => Ok(await service.CreateProductAsync(UserId, request, Request.Headers["Idempotency-Key"].FirstOrDefault(), ct));
    [HttpPut("{id:guid}"), Authorize(Policy = "SellerOrAdmin")] public async Task<IActionResult> Update(Guid id, UpdateProductRequest request, CancellationToken ct) => Ok(await service.UpdateProductAsync(id, request, ct));
    [HttpDelete("{id:guid}"), Authorize(Policy = "SellerOrAdmin")] public async Task<IActionResult> Delete(Guid id, CancellationToken ct) { await service.DeleteProductAsync(id, ct); return NoContent(); }
}
