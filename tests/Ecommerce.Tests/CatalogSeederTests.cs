using Ecommerce.Application.Catalog;
using Microsoft.Extensions.DependencyInjection;

namespace Ecommerce.Tests;

// The API host runs in Development under WebApplicationFactory, so the startup
// seeder has already filled the in-memory database by the time a client is created.
public sealed class CatalogSeederTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public CatalogSeederTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task DevelopmentHost_SeedsDummyCatalogOnStartup()
    {
        using var scope = _factory.Services.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<ICatalogSeeder>().SeedAsync();

        Assert.True(result.Categories > 0);
        Assert.True(result.Products > 0);
    }

    [Fact]
    public async Task SeedAsync_IsIdempotent_SecondRunReturnsSameCounts()
    {
        using var scope = _factory.Services.CreateScope();
        var seeder = scope.ServiceProvider.GetRequiredService<ICatalogSeeder>();

        var first = await seeder.SeedAsync();
        var second = await seeder.SeedAsync();

        Assert.Equal(first, second);
    }
}
