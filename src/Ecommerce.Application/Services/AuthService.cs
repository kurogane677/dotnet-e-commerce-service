using System.Net;
using AutoMapper;
using Ecommerce.Application.Models.Requests;
using Ecommerce.Application.Repositories;
using Ecommerce.Domain.Entities.Authorization;
using Ecommerce.Domain.Entities.User;
namespace Ecommerce.Application.Services;
internal sealed class AuthService(IAuthRepository repository, IUnitOfWork unitOfWork, IMapper mapper, ITokenService tokens) : IAuthService
{
    public async Task<string> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        if (await repository.ExistsByEmailAsync(request.email, ct)) throw new ArgumentException("Email already registered");
        if (await repository.ExistsByUsernameAsync(request.username, ct)) throw new ArgumentException("Username already taken");
        var user = mapper.Map<Users>(request); user.Password = BCrypt.Net.BCrypt.HashPassword(request.password); var customerRole = await repository.FindRoleByNameAsync("CUSTOMER", ct) ?? throw new InvalidOperationException("Customer role is not configured"); user.UserRoles.Add(new UserRoles { UserId = user.Id, RoleId = customerRole.Id, Role = customerRole }); await repository.CreateAsync(user, ct); await unitOfWork.SaveChangesAsync(ct); return "User registered successfully";
    }
    public async Task<AuthResult> LoginAsync(LoginRequest request, string? deviceName, string? ipAddress, string? userAgent, CancellationToken ct = default)
    {
        var user = await repository.FindByEmailAsync(request.email, ct);
        if (user is null || user.DeletedAt is not null || !BCrypt.Net.BCrypt.Verify(request.password, user.Password)) throw new UnauthorizedAccessException("Invalid credentials");
        return await IssueAsync(user, deviceName, ipAddress, userAgent, ct);
    }
    public async Task<AuthResult> RefreshAsync(RefreshRequest request, string? deviceName, string? ipAddress, string? userAgent, CancellationToken ct = default)
    {
        var hash = tokens.HashRefreshToken(request.RefreshToken); var current = await repository.FindRefreshTokenAsync(hash, ct);
        if (current is null || current.ExpiresAt <= DateTime.UtcNow) throw new UnauthorizedAccessException("Invalid refresh token");
        if (current.ReplacedById is not null) { await RevokeAllAsync(current.UserId, ct); throw new UnauthorizedAccessException("Refresh token reuse detected"); }
        if (current.RevokedAt is not null) throw new UnauthorizedAccessException("Invalid refresh token");
        var user = current.User; if (user.DeletedAt is not null) throw new UnauthorizedAccessException("Invalid refresh token");
        current.LastUsedAt = DateTime.UtcNow;
        var result = await IssueAsync(user, deviceName, ipAddress, userAgent, ct, current);
        return result;
    }
    public async Task RevokeAsync(RevokeRequest request, CancellationToken ct = default)
    {
        var current = await repository.FindRefreshTokenAsync(tokens.HashRefreshToken(request.RefreshToken), ct); if (current is null || current.RevokedAt is not null) return; current.RevokedAt = DateTime.UtcNow; await unitOfWork.SaveChangesAsync(ct);
    }
    public async Task RevokeAllAsync(Guid userId, CancellationToken ct = default)
    {
        foreach (var token in await repository.GetActiveRefreshTokensAsync(userId, ct)) token.RevokedAt = DateTime.UtcNow; await unitOfWork.SaveChangesAsync(ct);
    }
    private async Task<AuthResult> IssueAsync(Users user, string? device, string? ip, string? agent, CancellationToken ct, RefreshTokens? replaced = null)
    {
        var raw = tokens.CreateRefreshToken(); var now = DateTime.UtcNow; var access = tokens.CreateTokens(user, raw); var refresh = new RefreshTokens { UserId = user.Id, TokenHash = tokens.HashRefreshToken(raw), DeviceName = device, IpAddress = IPAddress.TryParse(ip, out var parsedIp) ? parsedIp : null, UserAgent = agent, IssuedAt = now, ExpiresAt = access.RefreshTokenExpiresAt, LastUsedAt = now };
        await repository.AddRefreshTokenAsync(refresh, ct); if (replaced is not null) { replaced.RevokedAt = now; replaced.ReplacedBy = refresh; } await unitOfWork.SaveChangesAsync(ct); return new AuthResult(access, user.Username, user.Email);
    }
}
