using System.ComponentModel.DataAnnotations;
using Ecommerce.Common.Responses;

namespace Ecommerce.Application.Services;

public sealed record AuthTokenResponse(string AccessToken, string RefreshToken, DateTime AccessTokenExpiresAt, DateTime RefreshTokenExpiresAt);
public sealed record RefreshRequest([Required] string RefreshToken);
public sealed record RevokeRequest([Required] string RefreshToken);
public sealed record AuthResult(AuthTokenResponse tokens, string username, string email);
public sealed record AuthResponseEnvelope(AuthResult Data, string Message);
