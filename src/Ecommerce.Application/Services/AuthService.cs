using AutoMapper;
using Ecommerce.Application.Models.Requests;
using Ecommerce.Application.Models.Responses;
using Ecommerce.Application.Repositories;
using Ecommerce.Common.Responses;
using Ecommerce.Domain.Entities.User;

namespace Ecommerce.Application.Services;

public class AuthService : IAuthService
{
    private readonly IAuthRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IJwtService _jwtService;

    internal AuthService(
        IAuthRepository repository,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IJwtService jwtService)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _jwtService = jwtService;
    }

    public async Task<string> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        if (await _repository.ExistsByEmailAsync(request.email, cancellationToken))
            throw new ArgumentException("Email already registered");

        if (await _repository.ExistsByUsernameAsync(request.username, cancellationToken))
            throw new ArgumentException("Username already taken");

        var user = _mapper.Map<Users>(request);
        user.Password = BCrypt.Net.BCrypt.HashPassword(request.password);

        await _repository.CreateAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return "User registered successfully";
    }

    public async Task<BaseResponse<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _repository.FindByEmailAsync(request.email, cancellationToken);
        if (user == null || !BCrypt.Net.BCrypt.Verify(request.password, user.Password))
            throw new UnauthorizedAccessException("Invalid credentials");

        return new BaseResponse<AuthResponse>
        {
            data = new AuthResponse
            {
                token = _jwtService.GenerateToken(user)
            },
            message = "Login successful"
        };
    }
}
