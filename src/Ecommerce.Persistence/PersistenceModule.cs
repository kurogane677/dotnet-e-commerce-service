using Ecommerce.Application.Common.Storage;
using Ecommerce.Application.Repositories;
using Ecommerce.Persistence.Repositories;
using Ecommerce.Persistence.Repositories.Catalog;
using Ecommerce.Persistence.Repositories.Cart;
using Ecommerce.Persistence.Repositories.Checkout;
using Ecommerce.Persistence.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace Ecommerce.Persistence;
public static class PersistenceModule
{
    public static IServiceCollection AddPersistenceModule(this IServiceCollection services, IConfiguration configuration)
    {
        var cs = configuration.GetConnectionString("DefaultConnection"); if (!services.Any(d => d.ServiceType == typeof(DbContextOptions<DatabaseContext>))) services.AddDbContext<DatabaseContext>(o => o.UseNpgsql(cs).UseSnakeCaseNamingConvention());
        services.AddScoped<IUnitOfWork, UnitOfWork>(); services.AddScoped<IAuthRepository, AuthRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IUserProfileRepository, UserProfileRepository>();
        services.AddScoped<IAddressRepository, AddressRepository>();
        services.AddScoped<IMembershipRepository, MembershipRepository>();
        services.AddScoped<ICatalogRepository, CatalogRepository>();
        services.AddScoped<ICartRepository, CartRepository>();
        services.AddScoped<ICheckoutRepository, CheckoutRepository>();
        services.AddScoped<IProductImageRepository, ProductImageRepository>();

        services.Configure<CloudflareR2Options>(configuration.GetSection(CloudflareR2Options.SectionName));
        var r2Config = configuration.GetSection(CloudflareR2Options.SectionName).Get<CloudflareR2Options>();
        if (r2Config is not null && !string.IsNullOrWhiteSpace(r2Config.AccountId) && !string.IsNullOrWhiteSpace(r2Config.AccessKeyId))
        {
            services.AddSingleton<IStorageService, CloudflareR2StorageService>();
        }
        else
        {
            services.AddSingleton<IStorageService, InMemoryStorageService>();
        }

        return services;
    }
}
