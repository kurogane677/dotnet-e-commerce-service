using Ecommerce.Application.Repositories;
using Ecommerce.Persistence.Repositories;
using Ecommerce.Persistence.Repositories.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ecommerce.Persistence;

public static class PersistenceModule
{
    public static IServiceCollection AddPersistenceModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        if (!services.Any(d => d.ServiceType == typeof(DbContextOptions<DatabaseContext>)))
        {
            services.AddDbContext<DatabaseContext>(options =>
            {
                if (!string.IsNullOrEmpty(connectionString))
                {
                    options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention();
                }
            });
        }

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IAuthRepository, AuthRepository>();
        services.AddScoped<ICatalogRepository, CatalogRepository>();

        return services;
    }
}
