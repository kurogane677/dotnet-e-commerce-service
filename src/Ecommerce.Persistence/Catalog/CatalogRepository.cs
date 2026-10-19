using Ecommerce.Application.Repositories;
using Ecommerce.Domain.Entities.Product;
using Microsoft.EntityFrameworkCore;
namespace Ecommerce.Persistence.Repositories.Catalog;
internal sealed class CatalogRepository(DatabaseContext context) : ICatalogRepository
{
    public async Task<IReadOnlyList<Categories>> GetCategoriesAsync(CancellationToken ct) => await context.Categories.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct);
    public Task<Categories?> GetCategoryAsync(Guid id, CancellationToken ct) => context.Categories.FirstOrDefaultAsync(x => x.Id == id, ct);
    public Task<bool> CategoryExistsAsync(Guid id, CancellationToken ct) => context.Categories.AnyAsync(x => x.Id == id, ct);
    public async Task AddCategoryAsync(Categories category, CancellationToken ct) => await context.Categories.AddAsync(category, ct);
    public async Task<(IReadOnlyList<Products> Items, int Total)> GetProductsAsync(string? search, Guid? categoryId, int page, int limit, CancellationToken ct)
    {
        var query = context.Products.AsNoTracking().AsQueryable(); if (categoryId is not null) query = query.Where(x => x.CategoryId == categoryId); if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => EF.Functions.ILike(x.Name, $"%{search.Trim()}%")); var total = await query.CountAsync(ct); var items = await query.OrderBy(x => x.Name).Skip((page - 1) * limit).Take(limit).ToListAsync(ct); return (items, total);
    }
    public Task<Products?> GetProductAsync(Guid id, CancellationToken ct) => context.Products.FirstOrDefaultAsync(x => x.Id == id, ct);
    public Task<bool> ProductSkuExistsAsync(string sku, CancellationToken ct) => context.Products.IgnoreQueryFilters().AnyAsync(x => x.Sku == sku, ct);
    public Task<Products?> GetProductBySkuAsync(string sku, CancellationToken ct) => context.Products.FirstOrDefaultAsync(x => x.Sku == sku && x.IsActive, ct);
    public Task<Products?> GetProductByIdempotencyKeyAsync(Guid actorId, string key, CancellationToken ct) => context.Products.FirstOrDefaultAsync(x => x.IdempotencyActorId == actorId && x.IdempotencyKey == key, ct);
    public async Task AddProductAsync(Products product, CancellationToken ct) => await context.Products.AddAsync(product, ct);
}
