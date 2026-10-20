using System.ComponentModel.DataAnnotations;

namespace Ecommerce.Application.Catalog;

public sealed record CategoryResponse(Guid Id, string Name, Guid? ParentId);
public sealed record CreateCategoryRequest([Required, MinLength(2), MaxLength(100)] string Name, Guid? ParentId);
public sealed record UpdateCategoryRequest([Required, MinLength(2), MaxLength(100)] string Name, Guid? ParentId);

public sealed record ProductResponse(
    Guid Id,
    Guid? CategoryId,
    string Name,
    string? Description,
    decimal Price,
    string Sku,
    int StockQty,
    bool IsActive,
    string? AttributesJson,
    IReadOnlyList<ProductImageResponse>? Images = null
);
public sealed record ProductQuery(string? Search, Guid? CategoryId, decimal? MinPrice = null, decimal? MaxPrice = null, int Page = 1, int Limit = 20);
public sealed record CreateProductRequest(Guid? CategoryId, [Required, MinLength(2), MaxLength(200)] string Name, string? Description, [Range(typeof(decimal), "0", "79228162514264337593543950335")] decimal Price, [MaxLength(50)] string? Sku, [Range(0, int.MaxValue)] int StockQty, string? AttributesJson);
public sealed record UpdateProductRequest(Guid? CategoryId, [Required, MinLength(2), MaxLength(200)] string Name, string? Description, [Range(typeof(decimal), "0", "79228162514264337593543950335")] decimal Price, [MaxLength(50)] string? Sku, [Range(0, int.MaxValue)] int StockQty, bool IsActive, string? AttributesJson);
