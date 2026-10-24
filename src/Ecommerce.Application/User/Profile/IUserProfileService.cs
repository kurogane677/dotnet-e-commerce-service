namespace Ecommerce.Application.Profile;
public interface IUserProfileService
{
    Task<UserProfileResponse> GetAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<UserProfileResponse>> GetAllAsync(CancellationToken ct = default);
    Task<UserProfileResponse> UpdateAsync(Guid userId, UpdateProfileRequest request, CancellationToken ct = default);
    Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid userId, CancellationToken ct = default);
}
