using Microsoft.Extensions.DependencyInjection;

namespace Ecommerce.Common;

public static class CommonModule
{
    public static IServiceCollection AddCommonModule(this IServiceCollection services)
    {
        // Register any common singleton/scoped services if needed
        return services;
    }
}
