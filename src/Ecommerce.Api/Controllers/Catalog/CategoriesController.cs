using Ecommerce.Application.Catalog;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
namespace Ecommerce.Api.Controllers.Catalog;
[ApiController, Route("api/categories")]
[Authorize]
public sealed class CategoriesController(ICatalogService service) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> Get(CancellationToken ct) => Ok(await service.GetCategoriesAsync(ct));
    [HttpPost] public async Task<IActionResult> Create(CreateCategoryRequest request, CancellationToken ct) => Ok(await service.CreateCategoryAsync(request, ct));
    [HttpPut("{id:guid}")] public async Task<IActionResult> Update(Guid id, UpdateCategoryRequest request, CancellationToken ct) => Ok(await service.UpdateCategoryAsync(id, request, ct));
    [HttpDelete("{id:guid}")] public async Task<IActionResult> Delete(Guid id, CancellationToken ct) { await service.DeleteCategoryAsync(id, ct); return NoContent(); }
}
