namespace WebApplication1.Domain.Modules
{
    public static class AuthModule
    {
        public static IServiceCollection AddAuthModule(this IServiceCollection services)
        {
            // Register your services, repositories, etc. here
            services.AddScoped<Services.AuthService>();
            services.AddScoped<Repositories.AuthRepository>();
            return services;
        }
    }
}
