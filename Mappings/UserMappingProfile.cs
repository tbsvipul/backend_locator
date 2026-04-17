using AutoMapper;
using NaviDeals.AdminAPI.Models.Entities;
using NaviDeals.AdminAPI.DTOs.Users;
using NaviDeals.AdminAPI.DTOs.Auth;

namespace NaviDeals.AdminAPI.Mappings;

public class UserMappingProfile : Profile
{
    public UserMappingProfile()
    {
        CreateMap<AdminAccount, AdminProfileDto>();
    }
}
