using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using WebApplication1.Domain.Entities.Settings;
using WebApplication1.Domain.Entities.User;

namespace WebApplication1.Infrastructure.Services
{
    public class JwtService
    {

        private readonly ConfigurationService configurationService;

        public JwtService(ConfigurationService configurationService)
        {
            this.configurationService = configurationService;
        }

        public string GenerateToken(Users user)
        {
            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Username),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim("name", user.FullName)
            };

            JwtSetting? settings = this.configurationService.GetSection<JwtSetting>("Jwt") ?? null;

            if (settings.Equals(null) || settings == null) throw new KeyNotFoundException("Jwt settings not found in configuration.");

            var key = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(settings.key.ToString())
                );

            var creds = new SigningCredentials(
                    key,
                    SecurityAlgorithms.HmacSha256
                );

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
}
