using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Ecommerce.Application.Settings;
using Ecommerce.Domain.Entities.User;
using Microsoft.IdentityModel.Tokens;

namespace Ecommerce.Application.Services;

internal sealed class TokenService(IConfigurationService configuration) : ITokenService
{
    public AuthTokenResponse CreateTokens(Users user, string refreshToken)
    {
        var settings = configuration.GetSection<JwtSetting>("Jwt") ?? throw new KeyNotFoundException("Jwt settings not found");
        var now = DateTime.UtcNow;
        var accessExpires = now.AddMinutes(settings.accessTokenMinutes);
        var refreshExpires = now.AddDays(settings.refreshTokenDays);
        var jti = Guid.NewGuid().ToString("N");
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.UniqueName, user.Username),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.Jti, jti),
            new Claim("name", user.FullName)
        }.Concat(user.UserRoles.Select(x => new Claim(ClaimTypes.Role, x.Role.Name))).ToArray();
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.key));
        var token = new JwtSecurityToken(settings.issuer, settings.audience, claims, now, accessExpires, new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new AuthTokenResponse(new JwtSecurityTokenHandler().WriteToken(token), refreshToken, accessExpires, refreshExpires);
    }
    public string CreateRefreshToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    public string HashRefreshToken(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
    public string? GetUserId(string accessToken) => Read(accessToken, JwtRegisteredClaimNames.Sub);
    public string? GetJti(string accessToken) => Read(accessToken, JwtRegisteredClaimNames.Jti);
    private static string? Read(string token, string claim) { try { return new JwtSecurityTokenHandler().ReadJwtToken(token).Claims.FirstOrDefault(x => x.Type == claim)?.Value; } catch { return null; } }
}
