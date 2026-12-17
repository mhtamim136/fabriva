using AutoMapper;
using ExportDocTrackerPlatform.BLL.DTOs.Auth;
using ExportDocTrackerPlatform.BLL.DTOs.Documents;
using ExportDocTrackerPlatform.BLL.DTOs.Users;
using ExportDocTrackerPlatform.DAL.Model;

namespace ExportDocTrackerPlatform.BLL.Mapper
{
    public class ProgramMapper : Profile
    {
        public ProgramMapper()
        {
            // User & UserProfile
            CreateMap<User, UserDto>();
            CreateMap<UserProfile, UserProfileDto>();

            CreateMap<RegisterDto, User>()
                .ForMember(dest => dest.id, opt => opt.Ignore())
                .ForMember(dest => dest.password, opt => opt.Ignore())
                .ForMember(dest => dest.role, opt => opt.MapFrom(src => src.role!.Value));

            CreateMap<UpdateUserProfileDto, UserProfile>();

            // Document & Verification
            CreateMap<Document, DocumentDto>();
            CreateMap<DocumentVerification, DocumentVerificationDto>();
        }
    }
}
