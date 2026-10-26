using Ecommerce.Application;
using Ecommerce.Common;
using Ecommerce.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ecommerce.Bootstrap;

public static class ModuleRegistration
{
    public static IServiceCollection AddEcommerceModules(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        return services
            .AddCommonModule()
            .AddApplicationModule()
            .AddPersistenceModule(configuration);
    }
}
