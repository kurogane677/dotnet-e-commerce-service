using Ecommerce.Application.Repositories;
using Ecommerce.Domain.Entities.Product;
using Microsoft.EntityFrameworkCore;
namespace Ecommerce.Persistence.Repositories.Catalog;
internal sealed class CatalogRepository(DatabaseContext context) : ICatalogRepository
{
    public async Task<IReadOnlyList<Categories>> GetCategoriesAsync(CancellationToken ct) => await context.Categories.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct);
    public Task<Categories?> GetCategoryAsync(Guid id, CancellationToken ct) => context.Categories.FirstOrDefaultAsync(x => x.Id == id, ct);
    public Task<bool> CategoryExistsAsync(Guid id, CancellationToken ct) => context.Categories.AnyAsync(x => x.Id == id, ct);
    public Task<bool> CategoryNameExistsAsync(string name, Guid? excludeId, CancellationToken ct)
    {
        var lowered = name.Trim().ToLower();
        var query = context.Categories.Where(x => x.Name.ToLower() == lowered);
        if (excludeId is not null) query = query.Where(x => x.Id != excludeId.Value);
        return query.AnyAsync(ct);
    }
    public async Task AddCategoryAsync(Categories category, CancellationToken ct) => await context.Categories.AddAsync(category, ct);
    public async Task<(IReadOnlyList<Products> Items, int Total)> GetProductsAsync(string? search, Guid? categoryId, decimal? minPrice, decimal? maxPrice, int page, int limit, CancellationToken ct)
    {
        var query = context.Products.AsNoTracking().Where(x => x.IsActive);
        if (categoryId is not null) query = query.Where(x => x.CategoryId == categoryId);
        if (minPrice is not null) query = query.Where(x => x.Price >= minPrice.Value);
        if (maxPrice is not null) query = query.Where(x => x.Price <= maxPrice.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            if (context.Database.IsNpgsql())
            {
                query = query.Where(x => (x.SearchVector != null && x.SearchVector.Matches(EF.Functions.WebSearchToTsQuery("english", term))) || x.Sku == term);
            }
            else
            {
                // ponytail: in-memory provider has no FTS/tsvector; case-insensitive contains is enough for tests
                var lowered = term.ToLowerInvariant();
                query = query.Where(x => x.Name.ToLower().Contains(lowered) || (x.Description != null && x.Description.ToLower().Contains(lowered)) || x.Sku.ToLower().Contains(lowered));
            }
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .Include(x => x.Images)
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * limit)
            .Take(limit)
            .ToListAsync(ct);
        return (items, total);
    }
    public Task<Products?> GetProductAsync(Guid id, CancellationToken ct) => context.Products.Include(x => x.Images).FirstOrDefaultAsync(x => x.Id == id, ct);
    public Task<bool> ProductSkuExistsAsync(string sku, CancellationToken ct) => context.Products.IgnoreQueryFilters().AnyAsync(x => x.Sku == sku, ct);
    public Task<Products?> GetProductBySkuAsync(string sku, CancellationToken ct) => context.Products.Include(x => x.Images).FirstOrDefaultAsync(x => x.Sku == sku && x.IsActive, ct);
    public Task<Products?> GetProductByIdempotencyKeyAsync(Guid actorId, string key, CancellationToken ct) => context.Products.FirstOrDefaultAsync(x => x.IdempotencyActorId == actorId && x.IdempotencyKey == key, ct);
    public async Task AddProductAsync(Products product, CancellationToken ct) => await context.Products.AddAsync(product, ct);
}
