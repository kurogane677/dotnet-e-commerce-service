using Ecommerce.Application.Catalog;
using Ecommerce.Application.Repositories;
using Ecommerce.Common.Errors;
using Ecommerce.Domain.Entities.Product;

namespace Ecommerce.Application.Catalog;

internal sealed class ProductImageService(
    ICatalogRepository catalogRepository,
    IProductImageRepository imageRepository,
    IUnitOfWork unitOfWork
) : IProductImageService
{
    public async Task<IReadOnlyList<ProductImageResponse>> GetProductImagesAsync(Guid productId, CancellationToken ct = default)
    {
        var product = await catalogRepository.GetProductAsync(productId, ct)
            ?? throw new KeyNotFoundException("Product not found");

        var images = await imageRepository.GetImagesByProductIdAsync(productId, ct);
        return images.Select(Map).ToList();
    }

    public async Task<ProductImageResponse> AddProductImageAsync(
        Guid actorId,
        bool isAdmin,
        Guid productId,
        CreateProductImageRequest request,
        CancellationToken ct = default)
    {
        var product = await catalogRepository.GetProductAsync(productId, ct)
            ?? throw new KeyNotFoundException("Product not found");

        ValidateOwnership(product, actorId, isAdmin);

        var existingImages = await imageRepository.GetImagesByProductIdAsync(productId, ct);

        int sortOrder;
        if (request.SortOrder.HasValue)
        {
            if (existingImages.Any(x => x.SortOrder == request.SortOrder.Value))
            {
                throw new ConflictException($"Sort order {request.SortOrder.Value} is already in use for this product");
            }
            sortOrder = request.SortOrder.Value;
        }
        else
        {
            sortOrder = existingImages.Count == 0 ? 0 : existingImages.Max(x => x.SortOrder) + 1;
        }

        bool isPrimary = request.IsPrimary;
        if (existingImages.Count == 0)
        {
            // First image must be primary by default
            isPrimary = true;
        }
        else if (isPrimary)
        {
            // Unset existing primary images
            foreach (var existing in existingImages.Where(x => x.IsPrimary))
            {
                existing.IsPrimary = false;
            }
        }

        var image = new ProductImages
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            Url = request.Url.Trim(),
            SortOrder = sortOrder,
            IsPrimary = isPrimary,
            CreatedAt = DateTime.UtcNow
        };

        await imageRepository.AddImageAsync(image, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return Map(image);
    }

    public async Task<ProductImageResponse> UpdateProductImageAsync(
        Guid actorId,
        bool isAdmin,
        Guid productId,
        Guid imageId,
        UpdateProductImageRequest request,
        CancellationToken ct = default)
    {
        var product = await catalogRepository.GetProductAsync(productId, ct)
            ?? throw new KeyNotFoundException("Product not found");

        ValidateOwnership(product, actorId, isAdmin);

        var image = await imageRepository.GetImageByIdAsync(imageId, ct);
        if (image == null || image.ProductId != productId)
        {
            throw new KeyNotFoundException("Product image not found");
        }

        var existingImages = await imageRepository.GetImagesByProductIdAsync(productId, ct);

        if (request.SortOrder.HasValue && request.SortOrder.Value != image.SortOrder)
        {
            if (existingImages.Any(x => x.Id != imageId && x.SortOrder == request.SortOrder.Value))
            {
                throw new ConflictException($"Sort order {request.SortOrder.Value} is already in use for this product");
            }
            image.SortOrder = request.SortOrder.Value;
        }

        if (!string.IsNullOrWhiteSpace(request.Url))
        {
            image.Url = request.Url.Trim();
        }

        if (request.IsPrimary.HasValue)
        {
            if (request.IsPrimary.Value)
            {
                foreach (var other in existingImages.Where(x => x.Id != imageId && x.IsPrimary))
                {
                    other.IsPrimary = false;
                }
                image.IsPrimary = true;
            }
            else
            {
                // Cannot unset primary if it's the only image or only primary image without setting another
                if (image.IsPrimary && existingImages.Count(x => x.IsPrimary) <= 1)
                {
                    var fallback = existingImages.FirstOrDefault(x => x.Id != imageId);
                    if (fallback != null)
                    {
                        fallback.IsPrimary = true;
                        image.IsPrimary = false;
                    }
                    else
                    {
                        // Single image must remain primary
                        image.IsPrimary = true;
                    }
                }
                else
                {
                    image.IsPrimary = false;
                }
            }
        }

        await unitOfWork.SaveChangesAsync(ct);
        return Map(image);
    }

    public async Task DeleteProductImageAsync(
        Guid actorId,
        bool isAdmin,
        Guid productId,
        Guid imageId,
        CancellationToken ct = default)
    {
        var product = await catalogRepository.GetProductAsync(productId, ct)
            ?? throw new KeyNotFoundException("Product not found");

        ValidateOwnership(product, actorId, isAdmin);

        var image = await imageRepository.GetImageByIdAsync(imageId, ct);
        if (image == null || image.ProductId != productId)
        {
            throw new KeyNotFoundException("Product image not found");
        }

        var existingImages = await imageRepository.GetImagesByProductIdAsync(productId, ct);
        bool wasPrimary = image.IsPrimary;

        imageRepository.RemoveImage(image);

        if (wasPrimary)
        {
            var nextPrimary = existingImages
                .Where(x => x.Id != imageId)
                .OrderBy(x => x.SortOrder)
                .FirstOrDefault();

            if (nextPrimary != null)
            {
                nextPrimary.IsPrimary = true;
            }
        }

        await unitOfWork.SaveChangesAsync(ct);
    }

    private static void ValidateOwnership(Products product, Guid actorId, bool isAdmin)
    {
        if (isAdmin) return;

        // If product has no CreatedBy, or CreatedBy matches actorId
        if (string.IsNullOrWhiteSpace(product.CreatedBy) || !Guid.TryParse(product.CreatedBy, out var creatorId))
        {
            return;
        }

        if (creatorId != actorId)
        {
            throw new ForbiddenException("Forbidden: seller does not own this product");
        }
    }

    private static ProductImageResponse Map(ProductImages img) =>
        new(img.Id, img.ProductId, img.Url, img.SortOrder, img.IsPrimary);
}
