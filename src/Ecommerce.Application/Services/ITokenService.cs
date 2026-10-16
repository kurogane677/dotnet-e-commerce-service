using Ecommerce.Domain.Entities.User;

namespace Ecommerce.Application.Services;

internal interface ITokenService
{
    AuthTokenResponse CreateTokens(Users user, string refreshToken);
    string CreateRefreshToken();
    string HashRefreshToken(string token);
    string? GetUserId(string accessToken);
    string? GetJti(string accessToken);
}
