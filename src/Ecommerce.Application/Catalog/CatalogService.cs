using Ecommerce.Application.Repositories;
using Ecommerce.Common.Responses;
using Ecommerce.Domain.Entities.Product;
namespace Ecommerce.Application.Catalog;
internal sealed class CatalogService(ICatalogRepository repository, IUnitOfWork unitOfWork) : ICatalogService
{
    public async Task<IReadOnlyList<CategoryResponse>> GetCategoriesAsync(CancellationToken ct = default) => (await repository.GetCategoriesAsync(ct)).Select(Map).ToList();
    public async Task<CategoryResponse> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken ct = default)
    {
        await EnsureCategoryAsync(request.ParentId, ct);
        var category = new Categories { Name = request.Name.Trim(), ParentId = request.ParentId };
        await repository.AddCategoryAsync(category, ct); await unitOfWork.SaveChangesAsync(ct); return Map(category);
    }
    public async Task<CategoryResponse> UpdateCategoryAsync(Guid id, UpdateCategoryRequest request, CancellationToken ct = default)
    {
        var category = await repository.GetCategoryAsync(id, ct) ?? throw new KeyNotFoundException("Category not found");
        if (request.ParentId == id) throw new ArgumentException("Category cannot be its own parent");
        await EnsureCategoryAsync(request.ParentId, ct); category.Name = request.Name.Trim(); category.ParentId = request.ParentId; await unitOfWork.SaveChangesAsync(ct); return Map(category);
    }
    public async Task DeleteCategoryAsync(Guid id, CancellationToken ct = default)
    {
        var category = await repository.GetCategoryAsync(id, ct) ?? throw new KeyNotFoundException("Category not found"); category.DeletedAt = DateTime.UtcNow; await unitOfWork.SaveChangesAsync(ct);
    }
    public async Task<PagedResult<IReadOnlyList<ProductResponse>>> GetProductsAsync(ProductQuery query, CancellationToken ct = default)
    {
        var page = Math.Max(query.Page, 1); var limit = Math.Clamp(query.Limit, 1, 100); var (items, total) = await repository.GetProductsAsync(query.Search, query.CategoryId, page, limit, ct);
        return new PagedResult<IReadOnlyList<ProductResponse>> { Data = items.Select(Map).ToList(), Pagination = new Pagination { total = total, page = page, limit = limit, totalPage = (int)Math.Ceiling(total / (double)limit) } };
    }
    public async Task<ProductResponse?> GetProductAsync(Guid id, CancellationToken ct = default) => (await repository.GetProductAsync(id, ct)) is { } product ? Map(product) : null;
    public async Task<ProductResponse> CreateProductAsync(CreateProductRequest request, CancellationToken ct = default)
    {
        await EnsureCategoryAsync(request.CategoryId, ct); var product = new Products { CategoryId = request.CategoryId, Name = request.Name.Trim(), Description = request.Description, Price = request.Price, Sku = request.Sku, StockQty = request.StockQty, AttributesJson = request.AttributesJson }; await repository.AddProductAsync(product, ct); await unitOfWork.SaveChangesAsync(ct); return Map(product);
    }
    public async Task<ProductResponse> UpdateProductAsync(Guid id, UpdateProductRequest request, CancellationToken ct = default)
    {
        await EnsureCategoryAsync(request.CategoryId, ct); var product = await repository.GetProductAsync(id, ct) ?? throw new KeyNotFoundException("Product not found"); product.CategoryId = request.CategoryId; product.Name = request.Name.Trim(); product.Description = request.Description; product.Price = request.Price; product.Sku = request.Sku; product.StockQty = request.StockQty; product.IsActive = request.IsActive; product.AttributesJson = request.AttributesJson; await unitOfWork.SaveChangesAsync(ct); return Map(product);
    }
    public async Task DeleteProductAsync(Guid id, CancellationToken ct = default)
    {
        var product = await repository.GetProductAsync(id, ct) ?? throw new KeyNotFoundException("Product not found"); product.DeletedAt = DateTime.UtcNow; await unitOfWork.SaveChangesAsync(ct);
    }
    private async Task EnsureCategoryAsync(Guid? id, CancellationToken ct) { if (id is not null && !await repository.CategoryExistsAsync(id.Value, ct)) throw new KeyNotFoundException("Category not found"); }
    private static CategoryResponse Map(Categories x) => new(x.Id, x.Name, x.ParentId);
    private static ProductResponse Map(Products x) => new(x.Id, x.CategoryId, x.Name, x.Description, x.Price, x.Sku, x.StockQty, x.IsActive, x.AttributesJson);
}
