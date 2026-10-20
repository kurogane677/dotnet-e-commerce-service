using Ecommerce.Domain.Entities.Product;
namespace Ecommerce.Application.Repositories;
internal interface ICatalogRepository
{
    Task<IReadOnlyList<Categories>> GetCategoriesAsync(CancellationToken ct);
    Task<Categories?> GetCategoryAsync(Guid id, CancellationToken ct);
    Task<bool> CategoryExistsAsync(Guid id, CancellationToken ct);
    Task<bool> CategoryNameExistsAsync(string name, Guid? excludeId, CancellationToken ct);
    Task AddCategoryAsync(Categories category, CancellationToken ct);
    Task<(IReadOnlyList<Products> Items, int Total)> GetProductsAsync(string? search, Guid? categoryId, decimal? minPrice, decimal? maxPrice, int page, int limit, CancellationToken ct);
    Task<Products?> GetProductAsync(Guid id, CancellationToken ct);
    Task<bool> ProductSkuExistsAsync(string sku, CancellationToken ct);
    Task<Products?> GetProductBySkuAsync(string sku, CancellationToken ct);
    Task<Products?> GetProductByIdempotencyKeyAsync(Guid actorId, string key, CancellationToken ct);
    Task AddProductAsync(Products product, CancellationToken ct);
}
