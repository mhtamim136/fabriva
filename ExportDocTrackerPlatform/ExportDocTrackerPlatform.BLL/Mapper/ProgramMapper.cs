using AutoMapper;
using ExportDocTrackerPlatform.BLL.DTOs.Auth;
using ExportDocTrackerPlatform.BLL.DTOs.Shipments;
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

            // Shipment & ShipmentDocument
            CreateMap<ShipmentDocument, ShipmentDocumentDto>();

            CreateMap<Shipment, ShipmentDto>()
                .ForMember(dest => dest.order_number, opt => opt.MapFrom(src => src.ExportOrder != null ? src.ExportOrder.order_number : string.Empty))
                .ForMember(dest => dest.checklist, opt => opt.MapFrom(src => src.ShipmentDocuments.OrderBy(sd => sd.document_type)));

            CreateMap<CreateShipmentDto, Shipment>()
                .ForMember(dest => dest.id, opt => opt.Ignore())
                .ForMember(dest => dest.export_order_id, opt => opt.MapFrom(src => src.export_order_id!.Value))
                .ForMember(dest => dest.status, opt => opt.Ignore());
        }
    }
}
