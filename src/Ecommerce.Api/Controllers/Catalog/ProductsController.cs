using Ecommerce.Application.Catalog;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
namespace Ecommerce.Api.Controllers.Catalog;
[ApiController, Route("api/products")]
[Authorize]
public sealed class ProductsController(ICatalogService service) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> Get([FromQuery] ProductQuery query, CancellationToken ct) => Ok(await service.GetProductsAsync(query, ct));
    [HttpGet("{id:guid}")] public async Task<IActionResult> GetById(Guid id, CancellationToken ct) => (await service.GetProductAsync(id, ct)) is { } result ? Ok(result) : NotFound();
    [HttpPost] public async Task<IActionResult> Create(CreateProductRequest request, CancellationToken ct) => Ok(await service.CreateProductAsync(request, ct));
    [HttpPut("{id:guid}")] public async Task<IActionResult> Update(Guid id, UpdateProductRequest request, CancellationToken ct) => Ok(await service.UpdateProductAsync(id, request, ct));
    [HttpDelete("{id:guid}")] public async Task<IActionResult> Delete(Guid id, CancellationToken ct) { await service.DeleteProductAsync(id, ct); return NoContent(); }
}
