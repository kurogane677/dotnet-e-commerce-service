using AutoMapper;
using WebApplication1.Application.Models.Requests;
using WebApplication1.Domain.Entities.User;

namespace WebApplication1.Domain.Commons.Utilities
{
    public class AuthMapper : Profile
    {
        public AuthMapper()
        {
            CreateMap<RegisterRequest, Users>()
                .ForMember(
                    dest => dest.Password, 
                    opt => opt.Ignore()
                );
        }
    }
}
