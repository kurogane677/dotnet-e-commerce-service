using AutoMapper;
using WebApplication1.Application.models.responses;
using WebApplication1.Application.Models.Requests;
using WebApplication1.Domain.Repositories;
using WebApplication1.Domain.Entities.User;
using WebApplication1.Infrastructure.Services;
using WebApplication1.Application.Models.Responses;

namespace WebApplication1.Domain.Services
{
    public class AuthService
    {
        private readonly AuthRepository repository;
        private readonly IMapper mapper;
        private readonly JwtService jwtService;

        public AuthService(AuthRepository repository, IMapper mapper, JwtService jwtService)
        {
            this.repository = repository;
            this.mapper = mapper;
            this.jwtService = jwtService;
        }

        public async Task<string> register(RegisterRequest request)
        {
            try {
                Users user = mapper.Map<Users>(request);
                user.Password = BCrypt.Net.BCrypt.HashPassword(request.password);

                await repository.create(user);
                return "User registered successfully";
            }catch(Exception ex){
                throw new Exception(ex.Message);
            }
        }

        public async Task<BaseResponse<AuthResponse>> login(LoginRequest request)
        {
            Users? user = await repository.findOneByArgs(request.email);
            if (user == null) throw new KeyNotFoundException("User not found");
            return new BaseResponse<AuthResponse>
            {
                data = new AuthResponse
                {
                    token = jwtService.GenerateToken(user)
                },
                message = "Login successful"
            };
        }
    }
}
