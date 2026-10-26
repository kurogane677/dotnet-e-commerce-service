using Ecommerce.Application.Catalog;
using Ecommerce.Application.Common.Payment;
using Ecommerce.Application.Common.Storage;
using Ecommerce.Application.Repositories;
using Ecommerce.Persistence.Catalog;
using Ecommerce.Persistence.Order;
using Ecommerce.Persistence.Payment;
using Ecommerce.Persistence.Repositories;
using Ecommerce.Persistence.Repositories.Catalog;
using Ecommerce.Persistence.Repositories.Cart;
using Ecommerce.Persistence.Repositories.Checkout;
using Ecommerce.Persistence.Repositories.Payment;
using Ecommerce.Persistence.Seeders;
using Ecommerce.Persistence.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace Ecommerce.Persistence;
public static class PersistenceModule
{
    public static IServiceCollection AddPersistenceModule(this IServiceCollection services, IConfiguration configuration)
    {
        var cs = configuration.GetConnectionString("DefaultConnection");
        if (!services.Any(d => d.ServiceType == typeof(DbContextOptions<DatabaseContext>)))
        {
            services.AddDbContext<DatabaseContext>(o => o.UseNpgsql(cs)
                .UseSnakeCaseNamingConvention()
                .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning)));
        }
        services.AddScoped<IUnitOfWork, UnitOfWork>(); services.AddScoped<IAuthRepository, AuthRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IUserProfileRepository, UserProfileRepository>();
        services.AddScoped<IAddressRepository, AddressRepository>();
        services.AddScoped<IMembershipRepository, MembershipRepository>();
        services.AddScoped<ICatalogRepository, CatalogRepository>();
        services.AddScoped<ICartRepository, CartRepository>();
        services.AddScoped<ICheckoutRepository, CheckoutRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IProductImageRepository, ProductImageRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<ICatalogSeeder, CatalogSeeder>();
        services.AddHostedService<AccountSeeder>();

        services.Configure<MidtransOptions>(configuration.GetSection("Midtrans"));
        var midtransConfig = configuration.GetSection("Midtrans").Get<MidtransOptions>();
        if (midtransConfig is not null && !string.IsNullOrWhiteSpace(midtransConfig.ServerKey) && !midtransConfig.ServerKey.Contains("TEST_KEY_DUMMY"))
        {
            services.AddHttpClient<IPaymentGateway, MidtransPaymentGateway>();
        }
        else
        {
            services.AddSingleton<IPaymentGateway, InMemoryPaymentGateway>();
        }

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
