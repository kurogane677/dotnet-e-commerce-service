using Microsoft.Extensions.Configuration;

namespace Ecommerce.Application.Services;

public interface IConfigurationService
{
    string? GetString(string key);
    int GetNumber(string key);
    T? GetSection<T>(string key) where T : class;
}

public class ConfigurationService : IConfigurationService
{
    private readonly IConfiguration _configuration;

    public ConfigurationService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public string? GetString(string key) => _configuration.GetValue<string>(key);
    public int GetNumber(string key) => _configuration.GetValue<int>(key);
    public T? GetSection<T>(string key) where T : class => _configuration.GetSection(key).Get<T>();
}
