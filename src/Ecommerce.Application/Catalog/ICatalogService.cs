using Ecommerce.Common.Responses;
namespace Ecommerce.Application.Catalog;
public interface ICatalogService
{
    Task<IReadOnlyList<CategoryResponse>> GetCategoriesAsync(CancellationToken ct = default);
    Task<CategoryResponse> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken ct = default);
    Task<CategoryResponse> UpdateCategoryAsync(Guid id, UpdateCategoryRequest request, CancellationToken ct = default);
    Task DeleteCategoryAsync(Guid id, CancellationToken ct = default);
    Task<PagedResult<IReadOnlyList<ProductResponse>>> GetProductsAsync(ProductQuery query, CancellationToken ct = default);
    Task<ProductResponse?> GetProductAsync(Guid id, CancellationToken ct = default);
    Task<ProductResponse?> GetProductBySkuAsync(string sku, CancellationToken ct = default);
    Task<ProductResponse> CreateProductAsync(Guid actorId, CreateProductRequest request, string? idempotencyKey, CancellationToken ct = default);
    Task<ProductResponse> UpdateProductAsync(Guid id, UpdateProductRequest request, CancellationToken ct = default);
    Task DeleteProductAsync(Guid id, CancellationToken ct = default);
}
