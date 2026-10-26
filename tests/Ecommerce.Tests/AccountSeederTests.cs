using System.Net;
using System.Net.Http.Json;
using Ecommerce.Application.Models.Requests;
using Ecommerce.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ecommerce.Tests;

// Starts the API with AdminSeed and SellerSeed configured, like a fresh staging deployment
public sealed class SeededAccountsFactory : CustomWebApplicationFactory
{
    public const string Password = "Seeded-Password-123";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("AdminSeed:FullName", "Staging Admin");
        builder.UseSetting("AdminSeed:Username", "stagingadmin");
        builder.UseSetting("AdminSeed:Email", "Admin@Staging.Test");
        builder.UseSetting("AdminSeed:Password", Password);
        builder.UseSetting("SellerSeed:FullName", "Staging Seller");
        builder.UseSetting("SellerSeed:Username", "stagingseller");
        builder.UseSetting("SellerSeed:Email", "seller@staging.test");
        builder.UseSetting("SellerSeed:Password", Password);
        base.ConfigureWebHost(builder);
    }
}

public sealed class AccountSeederTests(SeededAccountsFactory factory) : IClassFixture<SeededAccountsFactory>
{
    [Theory]
    [InlineData("admin@staging.test", "ADMIN")]
    [InlineData("seller@staging.test", "SELLER")]
    public async Task ConfiguredAccounts_AreCreatedWithTheirRole_AndCanLogIn(string email, string role)
    {
        var client = factory.CreateClient();

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
            var user = await db.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role).SingleAsync(u => u.Email == email);
            Assert.Contains(user.UserRoles, ur => ur.Role.Name == role);
            Assert.True(user.EmailVerified);
        }

        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { email = email, password = SeededAccountsFactory.Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task Restarting_DoesNotDuplicateAccounts()
    {
        var seeder = factory.Services.GetServices<Microsoft.Extensions.Hosting.IHostedService>()
            .Single(service => service.GetType().Name == "AccountSeeder");
        await seeder.StartAsync(CancellationToken.None);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        Assert.Equal(1, await db.Users.CountAsync(u => u.Email == "admin@staging.test"));
        Assert.Equal(1, await db.Users.CountAsync(u => u.Email == "seller@staging.test"));
    }
}
