using AutoMapper;
using Ecommerce.Application.Catalog;
using Ecommerce.Application.Mappers;
using Ecommerce.Application.Repositories;
using Ecommerce.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Ecommerce.Application;

public static class ApplicationModule
{
    public static IServiceCollection AddApplicationModule(this IServiceCollection services)
    {
        services.AddScoped<IConfigurationService, ConfigurationService>();
        services.AddScoped<IJwtService, JwtService>();
        services.AddScoped<IAuthService>(sp => new AuthService(
            sp.GetRequiredService<IAuthRepository>(),
            sp.GetRequiredService<IUnitOfWork>(),
            sp.GetRequiredService<IMapper>(),
            sp.GetRequiredService<IJwtService>()
        ));
        services.AddScoped<ICatalogService>(sp => new CatalogService(
            sp.GetRequiredService<ICatalogRepository>(),
            sp.GetRequiredService<IUnitOfWork>()
        ));

        services.AddAutoMapper(cfg => cfg.AddProfile<AuthMapper>());
        return services;
    }
}
