namespace WebApplication1.Domain.Modules
{
    public static class UserModule
    {
        public static IServiceCollection AddUserModule(this IServiceCollection services)
        {
            // Register your services, repositories, etc. here
            services.AddScoped<Services.UserService>();
            services.AddScoped<Repositories.UserRepository>();
            return services;
        }
    }
}
