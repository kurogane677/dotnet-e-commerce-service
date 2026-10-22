using Ecommerce.Application.Catalog;
using Ecommerce.Persistence;
using Microsoft.Extensions.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ecommerce.Tests;

// WebApplicationFactory hosts Program with the Development environment, so the
// startup seeder has already run by the time the host is built.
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
        Assert.Equal("Development", _factory.Services.GetRequiredService<IHostEnvironment>().EnvironmentName);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();

        Assert.True(await db.Categories.AnyAsync());
        Assert.True(await db.Products.AnyAsync());
    }

    [Fact]
    public async Task SeedAsync_IsIdempotent()
    {
        using var scope = _factory.Services.CreateScope();
        var seeder = scope.ServiceProvider.GetRequiredService<ICatalogSeeder>();

        var before = await seeder.SeedAsync();
        var after = await seeder.SeedAsync();

        Assert.Equal(before, after);
        Assert.True(before.Categories > 0);
        Assert.True(before.Products > 0);
    }
}
