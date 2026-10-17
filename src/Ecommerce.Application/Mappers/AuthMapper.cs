using AutoMapper;
using Ecommerce.Application.Models.Requests;
using Ecommerce.Domain.Entities.User;

namespace Ecommerce.Application.Mappers;

public class AuthMapper : AutoMapper.Profile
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
