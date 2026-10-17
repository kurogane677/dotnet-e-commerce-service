using System.ComponentModel.DataAnnotations;
namespace Ecommerce.Application.Profile;
public sealed record UserProfileResponse(Guid Id, string FullName, string Username, string Email, string? AvatarUrl, bool EmailVerified, DateTime CreatedAt);
public sealed record UpdateProfileRequest([Required, MinLength(2), MaxLength(200)] string FullName, [Required, MinLength(3), MaxLength(15)] string Username, [Required, EmailAddress, MaxLength(150)] string Email, [MaxLength(500)] string? AvatarUrl);
public sealed record ChangePasswordRequest([Required] string CurrentPassword, [Required, MinLength(8)] string NewPassword);
