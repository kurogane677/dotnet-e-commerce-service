using Ecommerce.Application.Repositories;
using Ecommerce.Domain.Entities.User;
namespace Ecommerce.Application.Profile;
internal sealed class UserProfileService(IUserProfileRepository repository, IUnitOfWork unitOfWork) : IUserProfileService
{
    public async Task<UserProfileResponse> GetAsync(Guid userId, CancellationToken ct = default) => Map(await repository.FindAsync(userId, ct) ?? throw new KeyNotFoundException("User not found"));
    public async Task<IReadOnlyList<UserProfileResponse>> GetAllAsync(CancellationToken ct = default)
    {
        var users = await repository.ListAsync(ct);
        return users.Select(Map).ToList();
    }
    public async Task<UserProfileResponse> UpdateAsync(Guid userId, UpdateProfileRequest request, CancellationToken ct = default)
    {
        var user = await repository.FindAsync(userId, ct) ?? throw new KeyNotFoundException("User not found");
        if (await repository.EmailExistsAsync(request.Email.Trim(), userId, ct)) throw new ArgumentException("Email already registered");
        if (await repository.UsernameExistsAsync(request.Username.Trim(), userId, ct)) throw new ArgumentException("Username already taken");
        user.FullName = request.FullName.Trim(); user.Username = request.Username.Trim(); user.Email = request.Email.Trim(); user.AvatarUrl = request.AvatarUrl?.Trim(); user.UpdatedAt = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(ct); return Map(user);
    }
    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken ct = default)
    {
        var user = await repository.FindAsync(userId, ct) ?? throw new KeyNotFoundException("User not found");
        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.Password)) throw new UnauthorizedAccessException("Current password is invalid");
        user.Password = BCrypt.Net.BCrypt.HashPassword(request.NewPassword); user.UpdatedAt = DateTime.UtcNow; await unitOfWork.SaveChangesAsync(ct);
    }
    public async Task DeleteAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await repository.FindAsync(userId, ct) ?? throw new KeyNotFoundException("User not found"); user.DeletedAt = DateTime.UtcNow; user.UpdatedAt = DateTime.UtcNow; await unitOfWork.SaveChangesAsync(ct);
    }
    private static UserProfileResponse Map(Users x) => new(x.Id, x.FullName, x.Username, x.Email, x.AvatarUrl, x.EmailVerified, x.CreatedAt);
}
