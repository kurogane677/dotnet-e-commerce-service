namespace Ecommerce.Application.Catalog;

public sealed record SeedCatalogResult(int CategoriesCount, int ProductsCount, string Message);

public interface ICatalogSeeder
{
    Task<SeedCatalogResult> SeedAsync(int categoryCount = 10, int productCount = 50, bool clearExisting = false, CancellationToken ct = default);
}
