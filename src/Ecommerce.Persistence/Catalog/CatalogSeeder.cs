using Bogus;
using Ecommerce.Application.Catalog;
using Ecommerce.Application.Repositories;
using Ecommerce.Domain.Entities.Product;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ecommerce.Persistence.Catalog;

internal sealed class CatalogSeeder(
    DatabaseContext context,
    IUnitOfWork unitOfWork,
    ILogger<CatalogSeeder> logger) : ICatalogSeeder
{
    public async Task<SeedCatalogResult> SeedAsync(
        int categoryCount = 10,
        int productCount = 50,
        bool clearExisting = false,
        CancellationToken ct = default)
    {
        if (clearExisting)
        {
            logger.LogInformation("Clearing existing unreferenced products and categories...");
            var referencedProductIds = await context.OrderItems
                .Select(oi => oi.ProductId)
                .Distinct()
                .ToListAsync(ct);

            var unreferencedProducts = await context.Products
                .Where(p => !referencedProductIds.Contains(p.Id))
                .ToListAsync(ct);

            context.Products.RemoveRange(unreferencedProducts);
            await unitOfWork.SaveChangesAsync(ct);

            var referencedCategoryIds = await context.Products
                .Where(p => p.CategoryId.HasValue)
                .Select(p => p.CategoryId!.Value)
                .Distinct()
                .ToListAsync(ct);

            var unreferencedCategories = await context.Categories
                .Where(c => !referencedCategoryIds.Contains(c.Id))
                .ToListAsync(ct);

            context.Categories.RemoveRange(unreferencedCategories);
            await unitOfWork.SaveChangesAsync(ct);
        }

        var existingCategoriesCount = await context.Categories.CountAsync(ct);
        var existingProductsCount = await context.Products.CountAsync(ct);

        if (!clearExisting && existingCategoriesCount >= categoryCount && existingProductsCount >= productCount)
        {
            logger.LogInformation("Database already has sufficient seeded data: {Categories} categories, {Products} products",
                existingCategoriesCount, existingProductsCount);
            return new SeedCatalogResult(existingCategoriesCount, existingProductsCount, "Database already seeded");
        }

        // Seed Categories with deterministic Faker
        Randomizer.Seed = new Random(42);

        var existingNames = await context.Categories
            .Select(c => c.Name.ToLower())
            .ToListAsync(ct);
        var existingNameSet = new HashSet<string>(existingNames, StringComparer.OrdinalIgnoreCase);

        var categoryFaker = new Faker();
        var addedCategories = new List<Categories>();

        while (addedCategories.Count + existingCategoriesCount < categoryCount)
        {
            var candidateName = categoryFaker.Commerce.Department();
            if (existingNameSet.Contains(candidateName))
            {
                candidateName = $"{candidateName} {categoryFaker.Commerce.ProductAdjective()}";
            }

            if (existingNameSet.Add(candidateName))
            {
                var category = new Categories
                {
                    Id = Guid.NewGuid(),
                    Name = candidateName,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = "SEEDER"
                };
                addedCategories.Add(category);
                await context.Categories.AddAsync(category, ct);
            }
        }

        if (addedCategories.Count > 0)
        {
            await unitOfWork.SaveChangesAsync(ct);
            logger.LogInformation("Seeded {Count} new categories", addedCategories.Count);
        }

        var allCategories = await context.Categories.ToListAsync(ct);
        var categoryIds = allCategories.Select(c => c.Id).ToList();

        // Seed Products
        var productFaker = new Faker();
        var addedProducts = new List<Products>();
        var existingSkus = await context.Products
            .IgnoreQueryFilters()
            .Select(p => p.Sku.ToUpper())
            .ToListAsync(ct);
        var existingSkuSet = new HashSet<string>(existingSkus, StringComparer.OrdinalIgnoreCase);

        var targetProductCount = Math.Max(0, productCount - existingProductsCount);

        for (int i = 0; i < targetProductCount; i++)
        {
            var productName = productFaker.Commerce.ProductName();
            var categoryId = categoryIds.Count > 0 ? productFaker.PickRandom(categoryIds) : (Guid?)null;
            var price = decimal.Parse(productFaker.Commerce.Price(min: 5, max: 2500, decimals: 2));
            var stock = productFaker.Random.Number(0, 500);

            var rawSku = $"PROD-{productFaker.Random.AlphaNumeric(6).ToUpper()}";
            while (existingSkuSet.Contains(rawSku))
            {
                rawSku = $"PROD-{productFaker.Random.AlphaNumeric(6).ToUpper()}";
            }
            existingSkuSet.Add(rawSku);

            var attributes = new
            {
                color = productFaker.Commerce.Color(),
                material = productFaker.Commerce.ProductMaterial(),
                weightKg = Math.Round(productFaker.Random.Double(0.1, 10.0), 2)
            };

            var product = new Products
            {
                Id = Guid.NewGuid(),
                CategoryId = categoryId,
                Name = productName,
                Description = productFaker.Commerce.ProductDescription(),
                Price = price,
                Sku = rawSku,
                StockQty = stock,
                IsActive = true,
                AttributesJson = System.Text.Json.JsonSerializer.Serialize(attributes),
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "SEEDER"
            };

            addedProducts.Add(product);
            await context.Products.AddAsync(product, ct);
        }

        if (addedProducts.Count > 0)
        {
            await unitOfWork.SaveChangesAsync(ct);
            logger.LogInformation("Seeded {Count} new products", addedProducts.Count);
        }

        var finalCategoryCount = await context.Categories.CountAsync(ct);
        var finalProductCount = await context.Products.CountAsync(ct);

        return new SeedCatalogResult(
            finalCategoryCount,
            finalProductCount,
            $"Successfully seeded {addedCategories.Count} categories and {addedProducts.Count} products");
    }
}
