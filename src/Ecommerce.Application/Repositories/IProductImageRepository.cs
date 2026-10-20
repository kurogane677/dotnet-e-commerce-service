using Ecommerce.Domain.Entities.Product;

namespace Ecommerce.Application.Repositories;

internal interface IProductImageRepository
{
    Task<IReadOnlyList<ProductImages>> GetImagesByProductIdAsync(Guid productId, CancellationToken ct = default);
    Task<ProductImages?> GetImageByIdAsync(Guid imageId, CancellationToken ct = default);
    Task<int> GetNextSortOrderAsync(Guid productId, CancellationToken ct = default);
    Task<bool> SortOrderExistsAsync(Guid productId, int sortOrder, Guid? excludeImageId = null, CancellationToken ct = default);
    Task<ProductImages?> GetPrimaryImageAsync(Guid productId, CancellationToken ct = default);
    Task AddImageAsync(ProductImages image, CancellationToken ct = default);
    void RemoveImage(ProductImages image);
}
