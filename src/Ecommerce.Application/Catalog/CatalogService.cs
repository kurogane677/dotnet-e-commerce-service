using Ecommerce.Application.Repositories;
using Ecommerce.Common.Errors;
using Ecommerce.Common.Responses;
using Ecommerce.Domain.Entities.Product;
namespace Ecommerce.Application.Catalog;
internal sealed class CatalogService(ICatalogRepository repository, IUnitOfWork unitOfWork) : ICatalogService
{
    public async Task<IReadOnlyList<CategoryResponse>> GetCategoriesAsync(CancellationToken ct = default) => (await repository.GetCategoriesAsync(ct)).Select(Map).ToList();
    public async Task<CategoryResponse> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken ct = default)
    {
        var trimmedName = request.Name.Trim();
        if (await repository.CategoryNameExistsAsync(trimmedName, null, ct)) throw new ConflictException($"Category with name '{trimmedName}' already exists");
        await EnsureCategoryAsync(request.ParentId, ct);
        var category = new Categories { Name = trimmedName, ParentId = request.ParentId };
        await repository.AddCategoryAsync(category, ct);
        try
        {
            await unitOfWork.SaveChangesAsync(ct);
            return Map(category);
        }
        catch (Exception ex) when (IsUniqueConstraintViolation(ex))
        {
            throw new ConflictException($"Category with name '{trimmedName}' already exists");
        }
    }
    public async Task<CategoryResponse> UpdateCategoryAsync(Guid id, UpdateCategoryRequest request, CancellationToken ct = default)
    {
        var category = await repository.GetCategoryAsync(id, ct) ?? throw new KeyNotFoundException("Category not found");
        var trimmedName = request.Name.Trim();
        if (await repository.CategoryNameExistsAsync(trimmedName, id, ct)) throw new ConflictException($"Category with name '{trimmedName}' already exists");
        if (request.ParentId == id) throw new ArgumentException("Category cannot be its own parent");
        if (request.ParentId is not null)
        {
            await EnsureNoCycleAsync(id, request.ParentId.Value, ct);
            await EnsureCategoryAsync(request.ParentId, ct);
        }
        category.Name = trimmedName;
        category.ParentId = request.ParentId;
        try
        {
            await unitOfWork.SaveChangesAsync(ct);
            return Map(category);
        }
        catch (Exception ex) when (IsUniqueConstraintViolation(ex))
        {
            throw new ConflictException($"Category with name '{trimmedName}' already exists");
        }
    }
    public async Task DeleteCategoryAsync(Guid id, CancellationToken ct = default)
    {
        var category = await repository.GetCategoryAsync(id, ct) ?? throw new KeyNotFoundException("Category not found"); category.DeletedAt = DateTime.UtcNow; await unitOfWork.SaveChangesAsync(ct);
    }
    public async Task<PagedResult<IReadOnlyList<ProductResponse>>> GetProductsAsync(ProductQuery query, CancellationToken ct = default)
    {
        var page = Math.Max(query.Page, 1);
        var limit = Math.Clamp(query.Limit, 1, 100);
        var (items, total) = await repository.GetProductsAsync(query.Search, query.CategoryId, query.MinPrice, query.MaxPrice, page, limit, ct);
        return new PagedResult<IReadOnlyList<ProductResponse>> { Data = items.Select(Map).ToList(), Pagination = new Pagination { total = total, page = page, limit = limit, totalPage = (int)Math.Ceiling(total / (double)limit) } };
    }
    public async Task<ProductResponse?> GetProductAsync(Guid id, CancellationToken ct = default) => (await repository.GetProductAsync(id, ct)) is { } product ? Map(product) : null;
    public async Task<ProductResponse?> GetProductBySkuAsync(string sku, CancellationToken ct = default) => (await repository.GetProductBySkuAsync(NormalizeSku(sku), ct)) is { } product ? Map(product) : null;
    public async Task<ProductResponse> CreateProductAsync(Guid actorId, CreateProductRequest request, string? idempotencyKey, CancellationToken ct = default)
    {
        await EnsureCategoryAsync(request.CategoryId, ct);
        var key = string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey.Trim();
        var fingerprint = Fingerprint(request);
        if (key is not null && await repository.GetProductByIdempotencyKeyAsync(actorId, key, ct) is { } existing)
        {
            if (!string.Equals(existing.IdempotencyFingerprint, fingerprint, StringComparison.Ordinal)) throw new ConflictException("Idempotency-Key was already used with a different request");
            return Map(existing);
        }
        var product = new Products { Id = Guid.NewGuid(), CategoryId = request.CategoryId, Name = request.Name.Trim(), Description = request.Description, Price = request.Price, Sku = "", IdempotencyActorId = key is null ? null : actorId, IdempotencyKey = key, IdempotencyFingerprint = key is null ? null : fingerprint, StockQty = request.StockQty, AttributesJson = request.AttributesJson, CreatedBy = actorId.ToString() };
        product.Sku = NormalizeSku(request.Sku);
        if (string.IsNullOrWhiteSpace(product.Sku)) product.Sku = GenerateSku(product.Name, product.Id);
        if (await repository.ProductSkuExistsAsync(product.Sku, ct)) throw new ConflictException("SKU already exists");
        await EnsureCategoryAsync(request.CategoryId, ct);
        await repository.AddProductAsync(product, ct);
        try
        {
            await unitOfWork.SaveChangesAsync(ct);
            return Map(product);
        }
        catch (Exception ex) when (IsUniqueConstraintViolation(ex))
        {
            if (key is not null && await repository.GetProductByIdempotencyKeyAsync(actorId, key, ct) is { } replay)
            {
                if (!string.Equals(replay.IdempotencyFingerprint, fingerprint, StringComparison.Ordinal)) throw new ConflictException("Idempotency-Key was already used with a different request");
                return Map(replay);
            }
            if (await repository.ProductSkuExistsAsync(product.Sku, ct)) throw new ConflictException("SKU already exists");
            throw;
        }
    }
    public async Task<ProductResponse> UpdateProductAsync(Guid id, UpdateProductRequest request, CancellationToken ct = default)
    {
        await EnsureCategoryAsync(request.CategoryId, ct);
        var product = await repository.GetProductAsync(id, ct) ?? throw new KeyNotFoundException("Product not found");
        var normalizedSku = string.IsNullOrWhiteSpace(request.Sku) ? product.Sku : NormalizeSku(request.Sku);
        if (!string.Equals(normalizedSku, product.Sku, StringComparison.Ordinal) && await repository.ProductSkuExistsAsync(normalizedSku, ct)) throw new ConflictException("SKU already exists");
        product.CategoryId = request.CategoryId;
        product.Name = request.Name.Trim();
        product.Description = request.Description;
        product.Price = request.Price;
        product.Sku = normalizedSku;
        product.StockQty = request.StockQty;
        product.IsActive = request.IsActive;
        product.AttributesJson = request.AttributesJson;
        try
        {
            await unitOfWork.SaveChangesAsync(ct);
            return Map(product);
        }
        catch (Exception ex) when (IsUniqueConstraintViolation(ex))
        {
            if (await repository.ProductSkuExistsAsync(normalizedSku, ct)) throw new ConflictException("SKU already exists");
            throw;
        }
    }
    public async Task DeleteProductAsync(Guid id, CancellationToken ct = default)
    {
        var product = await repository.GetProductAsync(id, ct) ?? throw new KeyNotFoundException("Product not found"); product.DeletedAt = DateTime.UtcNow; await unitOfWork.SaveChangesAsync(ct);
    }
    private async Task EnsureCategoryAsync(Guid? id, CancellationToken ct) { if (id is not null && !await repository.CategoryExistsAsync(id.Value, ct)) throw new KeyNotFoundException("Category not found"); }
    private async Task EnsureNoCycleAsync(Guid categoryId, Guid targetParentId, CancellationToken ct)
    {
        var visited = new HashSet<Guid> { categoryId };
        Guid? currentParentId = targetParentId;
        while (currentParentId is not null)
        {
            if (visited.Contains(currentParentId.Value))
            {
                throw new InvalidOperationException("Circular category hierarchy detected");
            }
            visited.Add(currentParentId.Value);
            var parent = await repository.GetCategoryAsync(currentParentId.Value, ct);
            if (parent is null || parent.DeletedAt is not null)
            {
                throw new KeyNotFoundException("Parent category not found or has been deleted");
            }
            currentParentId = parent.ParentId;
        }
    }
    private static string NormalizeSku(string? sku) => sku?.Trim().ToUpperInvariant() ?? "";
    private static string GenerateSku(string name, Guid id)
    {
        var slug = new string(name.Trim().ToUpperInvariant().Take(10).Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray()).Trim('_');
        return $"{slug}_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}_{id.ToString("N")[..8]}";
    }
    private static string Fingerprint(CreateProductRequest request) => System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(System.Text.Json.JsonSerializer.Serialize(request))) is var hash ? Convert.ToHexString(hash) : "";
    private static bool IsUniqueConstraintViolation(Exception ex) => ex.GetType().Name.Contains("DbUpdate") || ex.InnerException?.GetType().Name.Contains("PostgresException") == true || ex.Message.Contains("UNIQUE") || ex.InnerException?.Message.Contains("duplicate") == true;
    private static CategoryResponse Map(Categories x) => new(x.Id, x.Name, x.ParentId);
    private static ProductResponse Map(Products x) => new(
        x.Id,
        x.CategoryId,
        x.Name,
        x.Description,
        x.Price,
        x.Sku,
        x.StockQty,
        x.IsActive,
        x.AttributesJson,
        x.Images?.OrderBy(i => i.SortOrder).Select(i => new ProductImageResponse(i.Id, i.ProductId, i.Url, i.SortOrder, i.IsPrimary)).ToList()
    );
}
