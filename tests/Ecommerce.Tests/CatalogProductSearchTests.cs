using System.Net;
using System.Text.Json;
using Ecommerce.Domain.Entities.Product;
using Ecommerce.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ecommerce.Tests;

public sealed class CatalogProductSearchTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public CatalogProductSearchTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task List_FiltersByPriceRangeCategoryAndActiveState()
    {
        var categoryId = Guid.NewGuid();
        var marker = Guid.NewGuid().ToString("N")[..8];
        await AddProductsAsync(
            new Products { Name = $"Cheap {marker}", Price = 10m, Sku = $"CH-{marker}", StockQty = 1, CategoryId = categoryId },
            new Products { Name = $"Middle {marker}", Price = 50m, Sku = $"MD-{marker}", StockQty = 1, CategoryId = categoryId },
            new Products { Name = $"Pricey {marker}", Price = 90m, Sku = $"PR-{marker}", StockQty = 1, CategoryId = categoryId },
            new Products { Name = $"Inactive {marker}", Price = 50m, Sku = $"IN-{marker}", StockQty = 1, CategoryId = categoryId, IsActive = false });

        using var active = JsonDocument.Parse(await _client.GetStringAsync($"/api/products?search={marker}"));
        Assert.Equal(3, active.RootElement.GetProperty("data").GetArrayLength());
        Assert.Equal(3, active.RootElement.GetProperty("pagination").GetProperty("total").GetInt64());

        using var bounded = JsonDocument.Parse(await _client.GetStringAsync($"/api/products?search={marker}&minPrice=20&maxPrice=60"));
        Assert.Equal(1, bounded.RootElement.GetProperty("pagination").GetProperty("total").GetInt64());
        Assert.Equal($"Middle {marker}", bounded.RootElement.GetProperty("data")[0].GetProperty("name").GetString());

        using var inactive = JsonDocument.Parse(await _client.GetStringAsync($"/api/products?search={marker}"));
        Assert.DoesNotContain(inactive.RootElement.GetProperty("data").EnumerateArray(), x => x.GetProperty("name").GetString() == $"Inactive {marker}");

        using var explicitInactive = JsonDocument.Parse(await _client.GetStringAsync($"/api/products?search={marker}&isActive=false"));
        Assert.DoesNotContain(explicitInactive.RootElement.GetProperty("data").EnumerateArray(), x => x.GetProperty("name").GetString() == $"Inactive {marker}");

        using var byCategory = JsonDocument.Parse(await _client.GetStringAsync($"/api/products?categoryId={categoryId}"));
        Assert.Equal(3, byCategory.RootElement.GetProperty("pagination").GetProperty("total").GetInt64()); // inactive hidden
    }

    [Fact]
    public async Task List_MatchesDescriptionAndClampsBounds()
    {
        var marker = Guid.NewGuid().ToString("N")[..8];
        await AddProductsAsync(
            new Products { Name = "Plain Item", Description = $"waterproof {marker}", Price = 5m, Sku = $"DE-{marker}", StockQty = 1 },
            new Products { Name = "Other Item", Description = "nothing relevant", Price = 5m, Sku = $"OT-other", StockQty = 1 });

        using var described = JsonDocument.Parse(await _client.GetStringAsync($"/api/products?search={marker}"));
        Assert.Equal(1, described.RootElement.GetProperty("pagination").GetProperty("total").GetInt64());
        Assert.Equal("Plain Item", described.RootElement.GetProperty("data")[0].GetProperty("name").GetString());

        using var clamped = JsonDocument.Parse(await _client.GetStringAsync($"/api/products?page=0&limit=1000"));
        Assert.Equal(1, clamped.RootElement.GetProperty("pagination").GetProperty("page").GetInt32());
        Assert.Equal(100, clamped.RootElement.GetProperty("pagination").GetProperty("limit").GetInt32());
    }

    [Fact]
    public async Task List_ExcludesSoftDeletedProducts()
    {
        var marker = Guid.NewGuid().ToString("N")[..8];
        await AddProductsAsync(new Products { Name = $"Deleted {marker}", Price = 7m, Sku = $"DL-{marker}", StockQty = 1, DeletedAt = DateTime.UtcNow });

        var response = await _client.GetStringAsync($"/api/products?search={marker}");
        using var json = JsonDocument.Parse(response);
        Assert.Equal(0, json.RootElement.GetProperty("pagination").GetProperty("total").GetInt64());
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/products?search={marker}")).StatusCode);
    }

    private async Task AddProductsAsync(params Products[] products)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        foreach (var p in products) if (p.Id == Guid.Empty) p.Id = Guid.NewGuid();
        db.Products.AddRange(products);
        await db.SaveChangesAsync();
    }
}

/// <summary>
/// Postgres-only proof that search uses the generated tsvector column (FTS), not only ILIKE.
/// Skipped unless ECOMMERCE_TEST_POSTGRES is set; see tests/Ecommerce.Tests/README-postgres-fts.md.
/// </summary>
public sealed class CatalogFtsPostgresTests
{
    private static string? ConnectionString => Environment.GetEnvironmentVariable("ECOMMERCE_TEST_POSTGRES");

    [Fact]
    public async Task Postgres_SearchUsesTsVectorStemming()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString)) return; // environment-gated, no Postgres available

        var options = new DbContextOptionsBuilder<DatabaseContext>().UseNpgsql(ConnectionString).UseSnakeCaseNamingConvention().Options;
        await using var db = new DatabaseContext(options);
        var repo = new Ecommerce.Persistence.Repositories.Catalog.CatalogRepository(db);

        var marker = Guid.NewGuid().ToString("N")[..8];
        // "Runs" stems to 'run'; ILIKE '%runs%' would NOT match "Running"
        db.Products.Add(new Products { Id = Guid.NewGuid(), Name = $"Running {marker}", Description = "trail", Price = 12m, Sku = $"FTS-{marker}", StockQty = 3 });
        await db.SaveChangesAsync();

        // End-to-end repository call verifies translation without client-evaluation exception
        var (repoItems, repoTotal) = await repo.GetProductsAsync("runs", null, null, null, 1, 10, CancellationToken.None);
        Assert.True(repoTotal >= 1);
        Assert.Contains(repoItems, p => p.Sku == $"FTS-{marker}");

        var ftsMatches = await db.Products
            .Where(p => p.Sku == $"FTS-{marker}")
            .CountAsync(p => p.SearchVector != null && p.SearchVector.Matches(EF.Functions.WebSearchToTsQuery("english", "runs")));
        Assert.Equal(1, ftsMatches);

        var ilikeMatches = await db.Products.CountAsync(p => EF.Functions.ILike(p.Name, "%runs%"));
        Assert.Equal(0, ilikeMatches);

        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            await db.Database.ExecuteSqlRawAsync("SET LOCAL enable_seqscan = off;");
            var plan = await db.Database.SqlQuery<string>($"EXPLAIN (FORMAT TEXT) SELECT id FROM master.products WHERE is_active AND (search_vector @@ websearch_to_tsquery('english', 'runs') OR sku = 'runs')").ToListAsync();
            Assert.Contains(plan.SelectMany(p => p.Split('\n')), line => line.Contains("Bitmap Index Scan") || line.Contains("Index Scan") || line.Contains("BitmapOr"));
        }
    }
}
