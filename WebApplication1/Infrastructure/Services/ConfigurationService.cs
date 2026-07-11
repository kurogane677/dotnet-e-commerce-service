namespace WebApplication1.Infrastructure.Services
{
    public class ConfigurationService
    {
        private readonly IConfiguration configuration;

        public ConfigurationService(IConfiguration configuration)
        {
            this.configuration = configuration;
        }

        public string? GetString(string key) => this.configuration.GetValue<string>(key);
        public int GetNumber(string key) => this.configuration.GetValue<int>(key);
        public T? GetSection<T>(string key) where T : class => this.configuration.GetSection(key).Get<T>();
    }
}
