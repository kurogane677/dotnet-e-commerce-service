using Ecommerce.Application.Catalog;
using Ecommerce.Application.Common.Storage;
using Ecommerce.Application.Repositories;
using Ecommerce.Common.Errors;
using Ecommerce.Domain.Entities.Product;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;

namespace Ecommerce.Application.Catalog;

internal sealed class ProductImageService(
    ICatalogRepository catalogRepository,
    IProductImageRepository imageRepository,
    IUnitOfWork unitOfWork,
    IStorageService storageService
) : IProductImageService
{
    private const long MaxFileSizeInBytes = 1 * 1024 * 1024; // 1 MB
    private static readonly HashSet<string> AllowedMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg",
        "image/jpg",
        "image/png",
        "image/webp"
    };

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

    public async Task<ProductImageResponse> UploadProductImageAsync(
        Guid actorId,
        bool isAdmin,
        Guid productId,
        Stream fileStream,
        string fileName,
        string contentType,
        long fileLength,
        bool? isPrimary = null,
        int? sortOrder = null,
        CancellationToken ct = default)
    {
        var product = await catalogRepository.GetProductAsync(productId, ct)
            ?? throw new KeyNotFoundException("Product not found");

        ValidateOwnership(product, actorId, isAdmin);

        if (fileLength <= 0)
        {
            throw new ArgumentException("File cannot be empty.");
        }

        if (fileLength > MaxFileSizeInBytes)
        {
            throw new ArgumentException("File size exceeds 1MB limit.");
        }

        // Validate image content using ImageSharp
        Image imageFile;
        try
        {
            imageFile = await Image.LoadAsync(fileStream, ct);
        }
        catch (Exception)
        {
            throw new ArgumentException("Invalid image content. File is corrupted or not a valid image.");
        }

        using (imageFile)
        {
            var detectedMime = imageFile.Metadata.DecodedImageFormat?.DefaultMimeType;
            if (string.IsNullOrWhiteSpace(detectedMime) || !AllowedMimeTypes.Contains(detectedMime))
            {
                throw new ArgumentException("Invalid file format. Allowed types: JPEG, PNG, WEBP.");
            }

            // Convert to webp
            using var webpStream = new MemoryStream();
            await imageFile.SaveAsWebpAsync(webpStream, new WebpEncoder { Quality = 80 }, ct);
            webpStream.Position = 0;

            var imageId = Guid.NewGuid();
            var key = $"products/{productId}/{imageId}.webp";

            var publicUrl = await storageService.UploadFileAsync(key, webpStream, "image/webp", ct);

            var existingImages = await imageRepository.GetImagesByProductIdAsync(productId, ct);

            int resolvedSortOrder;
            if (sortOrder.HasValue)
            {
                if (existingImages.Any(x => x.SortOrder == sortOrder.Value))
                {
                    throw new ConflictException($"Sort order {sortOrder.Value} is already in use for this product");
                }
                resolvedSortOrder = sortOrder.Value;
            }
            else
            {
                resolvedSortOrder = existingImages.Count == 0 ? 0 : existingImages.Max(x => x.SortOrder) + 1;
            }

            bool resolvedIsPrimary = isPrimary ?? false;
            if (existingImages.Count == 0)
            {
                resolvedIsPrimary = true;
            }
            else if (resolvedIsPrimary)
            {
                foreach (var existing in existingImages.Where(x => x.IsPrimary))
                {
                    existing.IsPrimary = false;
                }
            }

            var image = new ProductImages
            {
                Id = imageId,
                ProductId = productId,
                Url = publicUrl,
                SortOrder = resolvedSortOrder,
                IsPrimary = resolvedIsPrimary,
                CreatedAt = DateTime.UtcNow
            };

            await imageRepository.AddImageAsync(image, ct);
            await unitOfWork.SaveChangesAsync(ct);

            return Map(image);
        }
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

        // Best effort storage cleanup if URL has a storage key pattern
        await TryCleanupStorageAsync(image.Url, ct);
    }

    private async Task TryCleanupStorageAsync(string url, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(url)) return;

        try
        {
            // Key format products/{productId}/{imageId}.{ext}
            const string marker = "products/";
            int index = url.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (index >= 0)
            {
                string key = url.Substring(index);
                await storageService.DeleteFileAsync(key, ct);
            }
        }
        catch
        {
            // Storage cleanup failure should not prevent DB deletion from completing
        }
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
