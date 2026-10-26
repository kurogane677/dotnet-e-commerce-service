using AutoMapper;
using Ecommerce.Application.Addresses;
using Ecommerce.Application.Membership;
using Ecommerce.Application.Order;
using Ecommerce.Application.Catalog;
using Ecommerce.Application.Cart;
using Ecommerce.Application.Checkout;
using Ecommerce.Application.Payments;
using Ecommerce.Application.Common.Payment;
using Ecommerce.Application.Mappers;
using Ecommerce.Application.Repositories;
using Ecommerce.Application.Profile;
using Ecommerce.Application.Services;
using Microsoft.Extensions.DependencyInjection;
namespace Ecommerce.Application;
public static class ApplicationModule
{
    public static IServiceCollection AddApplicationModule(this IServiceCollection services)
    {
        services.AddScoped<IConfigurationService, ConfigurationService>(); services.AddScoped<ITokenService, TokenService>(); services.AddScoped<IJwtService, JwtService>();
        services.AddScoped<IMembershipService>(sp => new MembershipService(
            sp.GetRequiredService<IMembershipRepository>(),
            sp.GetRequiredService<IUnitOfWork>(),
            sp.GetRequiredService<Ecommerce.Application.Common.Payment.IPaymentGateway>()));
        services.AddScoped<IAddressService>(sp => new AddressService(sp.GetRequiredService<IAddressRepository>(), sp.GetRequiredService<IUnitOfWork>()));
        services.AddScoped<IUserProfileService>(sp => new UserProfileService(sp.GetRequiredService<IUserProfileRepository>(), sp.GetRequiredService<IUnitOfWork>()));
        services.AddScoped<IRoleService>(sp => new RoleService(sp.GetRequiredService<IRoleRepository>(), sp.GetRequiredService<IUnitOfWork>()));
        services.AddScoped<IAuthService>(sp => new AuthService(sp.GetRequiredService<IAuthRepository>(), sp.GetRequiredService<IUnitOfWork>(), sp.GetRequiredService<IMapper>(), sp.GetRequiredService<ITokenService>()));
        services.AddScoped<ICatalogService>(sp => new CatalogService(sp.GetRequiredService<ICatalogRepository>(), sp.GetRequiredService<IUnitOfWork>()));
        services.AddScoped<ICartService>(sp => new CartService(sp.GetRequiredService<ICartRepository>(), sp.GetRequiredService<IUnitOfWork>()));
        services.AddScoped<ICheckoutService>(sp => new CheckoutService(sp.GetRequiredService<ICheckoutRepository>(), sp.GetRequiredService<IUnitOfWork>()));
        services.AddScoped<IOrderService>(sp => new OrderService(sp.GetRequiredService<IOrderRepository>()));
        services.AddScoped<IProductImageService>(sp => new ProductImageService(
            sp.GetRequiredService<ICatalogRepository>(),
            sp.GetRequiredService<IProductImageRepository>(),
            sp.GetRequiredService<IUnitOfWork>(),
            sp.GetRequiredService<Ecommerce.Application.Common.Storage.IStorageService>()));
        services.AddScoped<IPaymentWebhookHandler, OrderPaymentWebhookHandler>(sp => new OrderPaymentWebhookHandler(
            sp.GetRequiredService<IPaymentRepository>(),
            sp.GetRequiredService<IUnitOfWork>()));
        services.AddScoped<IPaymentWebhookHandler, MembershipPaymentWebhookHandler>(sp => new MembershipPaymentWebhookHandler(
            sp.GetRequiredService<IMembershipRepository>(),
            sp.GetRequiredService<IUnitOfWork>()));
        services.AddScoped<IPaymentService>(sp => new PaymentService(
            sp.GetRequiredService<IPaymentRepository>(),
            sp.GetRequiredService<IUnitOfWork>(),
            sp.GetRequiredService<IPaymentGateway>(),
            sp.GetRequiredService<IMembershipRepository>(),
            sp.GetServices<IPaymentWebhookHandler>()));
        services.AddAutoMapper(cfg => cfg.AddProfile<AuthMapper>());
        return services;
    }
}
