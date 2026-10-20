using Ecommerce.Application.Repositories;
using Ecommerce.Persistence.Repositories;
using Ecommerce.Persistence.Repositories.Catalog;
using Ecommerce.Persistence.Repositories.Cart;
using Ecommerce.Persistence.Repositories.Checkout;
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
        return services;
    }
}
