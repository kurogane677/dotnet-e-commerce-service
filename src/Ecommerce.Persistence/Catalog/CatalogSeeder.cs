using System.Text.Json;
using Ecommerce.Application.Catalog;
using Ecommerce.Domain.Entities.Product;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Persistence.Catalog;

/// <summary>
/// Development-only dummy catalog generator backed by Faker.Net.
/// Non-destructive: it only fills an empty catalog, so repeated runs are safe.
/// </summary>
internal sealed class CatalogSeeder(DatabaseContext context) : ICatalogSeeder
{
    private const int DefaultCategoryCount = 12;
    private const int DefaultProductCount = 60;

    public async Task<CatalogSeedResult> SeedAsync(CancellationToken ct = default)
    {
        // Dev databases may not be migrated yet; in-memory test databases are created by the host.
        if (context.Database.IsRelational())
        {
            await context.Database.MigrateAsync(ct);
        }

        if (await context.Categories.AnyAsync(ct) || await context.Products.AnyAsync(ct))
        {
            return new CatalogSeedResult(
                await context.Categories.CountAsync(ct),
                await context.Products.CountAsync(ct));
        }

        var rootCategories = new List<Categories>();
        var childCategories = new List<Categories>();
        var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < DefaultCategoryCount; i++)
        {
            var category = new Categories
            {
                Id = Guid.NewGuid(),
                Name = UniqueName(usedNames),
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "SEEDER"
            };

            // First half are roots, second half hang under a root (self-referencing FK needs persisted parents).
            if (i < DefaultCategoryCount / 2)
            {
                rootCategories.Add(category);
            }
            else
            {
                category.ParentId = rootCategories[i % rootCategories.Count].Id;
                childCategories.Add(category);
            }
        }

        context.Categories.AddRange(rootCategories);
        await context.SaveChangesAsync(ct);

        context.Categories.AddRange(childCategories);
        await context.SaveChangesAsync(ct);

        var categoryIds = rootCategories.Concat(childCategories).Select(c => c.Id).ToList();

        var products = new List<Products>();
        for (var i = 0; i < DefaultProductCount; i++)
        {
            products.Add(new Products
            {
                Id = Guid.NewGuid(),
                CategoryId = categoryIds[i % categoryIds.Count],
                Name = string.Join(" ", Faker.Lorem.Words(2)).ToUpperInvariant(),
                Description = Faker.Lorem.Sentence(),
                Price = Faker.RandomNumber.Next(500, 2_500_000) / 100m,
                Sku = $"PRD-{Guid.NewGuid():N}"[..24],
                StockQty = Faker.RandomNumber.Next(0, 500),
                IsActive = Faker.RandomNumber.Next(0, 10) > 1,
                AttributesJson = JsonSerializer.Serialize(new
                {
                    color = Faker.Lorem.Words(1).First(),
                    material = Faker.Lorem.Words(1).First(),
                    weightKg = Math.Round(Faker.RandomNumber.Next(100, 10_000) / 1000m, 2)
                }),
                CreatedAt = DateTime.UtcNow,
                CreatedBy = "SEEDER"
            });
        }

        context.Products.AddRange(products);
        await context.SaveChangesAsync(ct);

        return new CatalogSeedResult(categoryIds.Count, products.Count);
    }

    // Faker's word list is small, so names are deduplicated to satisfy the unique index on categories.name.
    private static string UniqueName(HashSet<string> usedNames)
    {
        for (var attempt = 0; ; attempt++)
        {
            var name = Faker.Extensions.StringExtensions.Capitalise(Faker.Lorem.GetFirstWord());
            if (attempt > 0)
            {
                name = $"{name} {attempt}";
            }

            if (usedNames.Add(name))
            {
                return name;
            }
        }
    }
}
