using AutoMapper;
using ExportDocTrackerPlatform.BLL.DTOs.Auth;
using ExportDocTrackerPlatform.BLL.DTOs.Banks;
using ExportDocTrackerPlatform.BLL.DTOs.Shipments;
using ExportDocTrackerPlatform.BLL.DTOs.Buyers;
using ExportDocTrackerPlatform.BLL.DTOs.Orders;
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

            // Shipment & ShipmentDocument
            CreateMap<ShipmentDocument, ShipmentDocumentDto>();

            CreateMap<Shipment, ShipmentDto>()
                .ForMember(dest => dest.order_number, opt => opt.MapFrom(src => src.ExportOrder != null ? src.ExportOrder.order_number : string.Empty))
                .ForMember(dest => dest.buyer_name, opt => opt.MapFrom(src => src.ExportOrder != null && src.ExportOrder.Buyer != null ? src.ExportOrder.Buyer.name : string.Empty))
                .ForMember(dest => dest.buyer_country, opt => opt.MapFrom(src => src.ExportOrder != null && src.ExportOrder.Buyer != null ? src.ExportOrder.Buyer.country : null))
                .ForMember(dest => dest.product_description, opt => opt.MapFrom(src => src.ExportOrder != null ? src.ExportOrder.product_description : null))
                .ForMember(dest => dest.advising_bank_name, opt => opt.MapFrom(src => src.ExportOrder != null && src.ExportOrder.AdvisingBank != null ? src.ExportOrder.AdvisingBank.name : null))
                .ForMember(dest => dest.row_version, opt => opt.MapFrom(src => Convert.ToBase64String(src.row_version ?? Array.Empty<byte>())))
                .ForMember(dest => dest.checklist, opt => opt.MapFrom(src => src.ShipmentDocuments.OrderBy(sd => sd.document_type)));

            CreateMap<CreateShipmentDto, Shipment>()
                .ForMember(dest => dest.id, opt => opt.Ignore())
                .ForMember(dest => dest.export_order_id, opt => opt.MapFrom(src => src.export_order_id!.Value))
                .ForMember(dest => dest.status, opt => opt.Ignore());

            // Buyer, Bank & ExportOrder
            CreateMap<Buyer, BuyerDto>()
                .ForMember(dest => dest.row_version, opt => opt.MapFrom(src => Convert.ToBase64String(src.row_version ?? Array.Empty<byte>())));
            CreateMap<CreateBuyerDto, Buyer>()
                .ForMember(dest => dest.id, opt => opt.Ignore())
                .ForMember(dest => dest.row_version, opt => opt.Ignore());

            CreateMap<Bank, BankDto>()
                .ForMember(dest => dest.row_version, opt => opt.MapFrom(src => Convert.ToBase64String(src.row_version ?? Array.Empty<byte>())));
            CreateMap<CreateBankDto, Bank>()
                .ForMember(dest => dest.id, opt => opt.Ignore())
                .ForMember(dest => dest.row_version, opt => opt.Ignore());

            CreateMap<ExportOrder, ExportOrderDto>()
                .ForMember(dest => dest.buyer_name, opt => opt.MapFrom(src => src.Buyer != null ? src.Buyer.name : string.Empty))
                .ForMember(dest => dest.advising_bank_name, opt => opt.MapFrom(src => src.AdvisingBank != null ? src.AdvisingBank.name : null))
                .ForMember(dest => dest.advising_bank_swift_bic, opt => opt.MapFrom(src => src.AdvisingBank != null ? src.AdvisingBank.swift_bic : null))
                .ForMember(dest => dest.row_version, opt => opt.MapFrom(src => Convert.ToBase64String(src.row_version ?? Array.Empty<byte>())));

            CreateMap<CreateExportOrderDto, ExportOrder>()
                .ForMember(dest => dest.id, opt => opt.Ignore())
                .ForMember(dest => dest.buyer_id, opt => opt.MapFrom(src => src.buyer_id!.Value))
                .ForMember(dest => dest.quantity, opt => opt.MapFrom(src => src.quantity!.Value))
                .ForMember(dest => dest.total_amount, opt => opt.MapFrom(src => src.total_amount!.Value))
                .ForMember(dest => dest.order_date, opt => opt.Ignore())
                .ForMember(dest => dest.status, opt => opt.Ignore());

            // Document & Verification
            CreateMap<Document, DocumentDto>()
                .ForMember(dest => dest.row_version, opt => opt.MapFrom(src => Convert.ToBase64String(src.row_version ?? Array.Empty<byte>())));
            CreateMap<DocumentVerification, DocumentVerificationDto>();
        }
    }
}
