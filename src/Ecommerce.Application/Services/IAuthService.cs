using Ecommerce.Application.Models.Requests;
using Ecommerce.Application.Models.Responses;
using Ecommerce.Common.Responses;

namespace Ecommerce.Application.Services;

public interface IAuthService
{
    Task<string> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<BaseResponse<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
}
