using Ecommerce.Application.Models.Requests;
namespace Ecommerce.Application.Services;
public interface IAuthService
{
    Task<string> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthResult> LoginAsync(LoginRequest request, string? deviceName, string? ipAddress, string? userAgent, CancellationToken ct = default);
    Task<AuthResult> RefreshAsync(RefreshRequest request, string? deviceName, string? ipAddress, string? userAgent, CancellationToken ct = default);
    Task RevokeAsync(RevokeRequest request, CancellationToken ct = default);
    Task RevokeAllAsync(Guid userId, CancellationToken ct = default);
}
