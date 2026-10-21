namespace Ecommerce.Application.Catalog;

/// <summary>
/// Fills an empty catalog with dummy data. Development-only.
/// </summary>
public interface ICatalogSeeder
{
    Task<CatalogSeedResult> SeedAsync(CancellationToken cancellationToken = default);
}

public sealed record CatalogSeedResult(int Categories, int Products);
