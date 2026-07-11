namespace WebApplication1.Infrastructure
{
    public static class AppModule
    {
        public static IServiceCollection AddAppModule(this IServiceCollection services)
        {
            // Register your services, repositories, etc. here
            services.AddScoped<Services.ConfigurationService>();
            services.AddScoped<Services.JwtService>();
            return services;
        }
    }
}
