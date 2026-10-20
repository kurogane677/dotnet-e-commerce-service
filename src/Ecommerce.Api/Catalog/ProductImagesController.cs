using System.Security.Claims;
using Ecommerce.Application.Catalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce.Api.Controllers.Catalog;

[ApiController]
[Route("api/products/{productId:guid}/images")]
public sealed class ProductImagesController(IProductImageService service) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? User.FindFirst("sub")?.Value
        ?? throw new UnauthorizedAccessException());

    private bool IsAdmin => User.IsInRole("ADMIN");

    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> GetImages(Guid productId, CancellationToken ct)
    {
        var images = await service.GetProductImagesAsync(productId, ct);
        return Ok(images);
    }

    [HttpPost, Authorize(Policy = "SellerOrAdmin")]
    public async Task<IActionResult> AddImage(Guid productId, [FromBody] CreateProductImageRequest request, CancellationToken ct)
    {
        var created = await service.AddProductImageAsync(UserId, IsAdmin, productId, request, ct);
        return CreatedAtAction(nameof(GetImages), new { productId }, created);
    }

    [HttpPost("upload"), Authorize(Policy = "SellerOrAdmin")]
    public async Task<IActionResult> UploadImage(
        Guid productId,
        [FromForm] IFormFile file,
        [FromForm] bool? isPrimary,
        [FromForm] int? sortOrder,
        CancellationToken ct)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { message = "File is required and cannot be empty." });
        }

        using var stream = file.OpenReadStream();
        var created = await service.UploadProductImageAsync(
            UserId,
            IsAdmin,
            productId,
            stream,
            file.FileName,
            file.ContentType,
            file.Length,
            isPrimary,
            sortOrder,
            ct);

        return CreatedAtAction(nameof(GetImages), new { productId }, created);
    }

    [HttpPut("{imageId:guid}"), Authorize(Policy = "SellerOrAdmin")]
    public async Task<IActionResult> UpdateImage(Guid productId, Guid imageId, [FromBody] UpdateProductImageRequest request, CancellationToken ct)
    {
        var updated = await service.UpdateProductImageAsync(UserId, IsAdmin, productId, imageId, request, ct);
        return Ok(updated);
    }

    [HttpDelete("{imageId:guid}"), Authorize(Policy = "SellerOrAdmin")]
    public async Task<IActionResult> DeleteImage(Guid productId, Guid imageId, CancellationToken ct)
    {
        await service.DeleteProductImageAsync(UserId, IsAdmin, productId, imageId, ct);
        return NoContent();
    }
}
