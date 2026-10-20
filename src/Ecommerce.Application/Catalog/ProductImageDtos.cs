using System.ComponentModel.DataAnnotations;

namespace Ecommerce.Application.Catalog;

public sealed record ProductImageResponse(Guid Id, Guid ProductId, string Url, int SortOrder, bool IsPrimary);

public sealed record CreateProductImageRequest(
    [Required, Url, MaxLength(1000)] string Url,
    [Range(0, int.MaxValue)] int? SortOrder = null,
    bool IsPrimary = false
);

public sealed record UpdateProductImageRequest(
    [Url, MaxLength(1000)] string? Url = null,
    [Range(0, int.MaxValue)] int? SortOrder = null,
    bool? IsPrimary = null
);
