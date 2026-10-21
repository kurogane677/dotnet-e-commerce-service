using System.ComponentModel.DataAnnotations;
using Ecommerce.Application.Catalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce.Api.Catalog;

public sealed record SeedCatalogRequest(
    [Range(1, 1000)] int Categories = 10,
    [Range(1, 10000)] int Products = 50,
    bool ClearExisting = false);

[ApiController]
[Route("api/catalog/seed")]
public sealed class CatalogSeedController(ICatalogSeeder seeder) : ControllerBase
{
    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Seed([FromBody] SeedCatalogRequest? request, CancellationToken ct)
    {
        var req = request ?? new SeedCatalogRequest();
        var result = await seeder.SeedAsync(req.Categories, req.Products, req.ClearExisting, ct);
        return Ok(result);
    }
}
