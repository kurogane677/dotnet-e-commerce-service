using Ecommerce.Application;
using Ecommerce.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ecommerce.Bootstrapper;

public static class BootstrapperModule
{
    public static IServiceCollection AddEcommerceModules(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddApplicationModule();
        services.AddPersistenceModule(configuration);
        return services;
    }
}
