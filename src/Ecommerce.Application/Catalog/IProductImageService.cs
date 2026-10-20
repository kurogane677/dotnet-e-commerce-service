using Ecommerce.Application.Catalog;

namespace Ecommerce.Application.Catalog;

public interface IProductImageService
{
    Task<IReadOnlyList<ProductImageResponse>> GetProductImagesAsync(Guid productId, CancellationToken ct = default);
    Task<ProductImageResponse> AddProductImageAsync(Guid actorId, bool isAdmin, Guid productId, CreateProductImageRequest request, CancellationToken ct = default);
    Task<ProductImageResponse> UpdateProductImageAsync(Guid actorId, bool isAdmin, Guid productId, Guid imageId, UpdateProductImageRequest request, CancellationToken ct = default);
    Task DeleteProductImageAsync(Guid actorId, bool isAdmin, Guid productId, Guid imageId, CancellationToken ct = default);
}
