using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Ecommerce.Application.Settings;
using Ecommerce.Domain.Entities.User;
using Microsoft.IdentityModel.Tokens;

namespace Ecommerce.Application.Services;

public interface IJwtService
{
    string GenerateToken(Users user);
}

public class JwtService : IJwtService
{
    private readonly IConfigurationService _configurationService;

    public JwtService(IConfigurationService configurationService)
    {
        _configurationService = configurationService;
    }

    public string GenerateToken(Users user)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Username),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim("name", user.FullName)
        };

        var settings = _configurationService.GetSection<JwtSetting>("Jwt")
                       ?? throw new KeyNotFoundException("Jwt settings not found in configuration.");

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.key));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: settings.issuer,
            audience: settings.audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMilliseconds(settings.expiresTime),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
