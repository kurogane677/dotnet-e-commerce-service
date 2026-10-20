using Ecommerce.Application.Repositories;
using Ecommerce.Domain.Entities.Product;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Persistence.Repositories.Catalog;

internal sealed class ProductImageRepository(DatabaseContext context) : IProductImageRepository
{
    public async Task<IReadOnlyList<ProductImages>> GetImagesByProductIdAsync(Guid productId, CancellationToken ct = default)
    {
        return await context.ProductImages
            .Where(x => x.ProductId == productId)
            .OrderBy(x => x.SortOrder)
            .ToListAsync(ct);
    }

    public async Task<ProductImages?> GetImageByIdAsync(Guid imageId, CancellationToken ct = default)
    {
        return await context.ProductImages.FirstOrDefaultAsync(x => x.Id == imageId, ct);
    }

    public async Task<int> GetNextSortOrderAsync(Guid productId, CancellationToken ct = default)
    {
        var max = await context.ProductImages
            .Where(x => x.ProductId == productId)
            .MaxAsync(x => (int?)x.SortOrder, ct);

        return (max ?? -1) + 1;
    }

    public async Task<bool> SortOrderExistsAsync(Guid productId, int sortOrder, Guid? excludeImageId = null, CancellationToken ct = default)
    {
        var query = context.ProductImages.Where(x => x.ProductId == productId && x.SortOrder == sortOrder);
        if (excludeImageId.HasValue)
        {
            query = query.Where(x => x.Id != excludeImageId.Value);
        }
        return await query.AnyAsync(ct);
    }

    public async Task<ProductImages?> GetPrimaryImageAsync(Guid productId, CancellationToken ct = default)
    {
        return await context.ProductImages
            .FirstOrDefaultAsync(x => x.ProductId == productId && x.IsPrimary, ct);
    }

    public async Task AddImageAsync(ProductImages image, CancellationToken ct = default)
    {
        await context.ProductImages.AddAsync(image, ct);
    }

    public void RemoveImage(ProductImages image)
    {
        context.ProductImages.Remove(image);
    }
}
