using AutoMapper;
using ExportDocTrackerPlatform.BLL.DTOs;
using ExportDocTrackerPlatform.BLL.DTOs.Buyers;
using ExportDocTrackerPlatform.DAL.Model;
using ExportDocTrackerPlatform.DAL.Repositories;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public class BuyerService : IBuyerService
    {
        private readonly IBuyerRepository _buyerRepository;
        private readonly IUserRepository _userRepository;
        private readonly ICurrentUserService _currentUserService;
        private readonly IMapper _mapper;

        public BuyerService(
            IBuyerRepository buyerRepository,
            IUserRepository userRepository,
            ICurrentUserService currentUserService,
            IMapper mapper)
        {
            _buyerRepository = buyerRepository;
            _userRepository = userRepository;
            _currentUserService = currentUserService;
            _mapper = mapper;
        }

        public async Task<ServiceResult<BuyerDto>> CreateAsync(CreateBuyerDto dto)
        {
            var normalizedName = dto.name.Trim();
            var normalizedCountry = dto.country.Trim();
            if (normalizedName.Length < 2)
            {
                return ServiceResult<BuyerDto>.Fail(ServiceStatusCodes.BadRequest, "Buyer name must be at least 2 non-whitespace characters.");
            }
            if (normalizedCountry.Length < 2)
            {
                return ServiceResult<BuyerDto>.Fail(ServiceStatusCodes.BadRequest, "Country must be at least 2 non-whitespace characters.");
            }

            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return ServiceResult<BuyerDto>.Fail(ServiceStatusCodes.Unauthorized, "Unauthorized.");
            }
            if (dto.user_id.HasValue && currentUser.role != UserRole.Admin)
            {
                return ServiceResult<BuyerDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: only Admin can link a login user to a buyer.");
            }
            if (dto.exporter_user_id.HasValue && currentUser.role != UserRole.Admin)
            {
                return ServiceResult<BuyerDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: only Admin can assign a buyer to a specific exporter.");
            }

            Guid? ownerExporterId = currentUser.id;
            if (currentUser.role == UserRole.Admin)
            {
                if (!dto.exporter_user_id.HasValue || dto.exporter_user_id.Value == Guid.Empty)
                {
                    return ServiceResult<BuyerDto>.Fail(ServiceStatusCodes.BadRequest, "Admin must specify a valid exporter_user_id when creating a buyer.");
                }
                var exporterCheck = await ValidateExporterOwnerAsync(dto.exporter_user_id.Value);
                if (!exporterCheck.IsSuccess)
                {
                    return ServiceResult<BuyerDto>.Fail(exporterCheck.StatusCode, exporterCheck.Message!);
                }
                ownerExporterId = dto.exporter_user_id.Value;
            }

            var userValidation = await ValidateLinkedUserAsync(dto.user_id, excludeBuyerId: null);
            if (!userValidation.IsSuccess)
            {
                return ServiceResult<BuyerDto>.Fail(userValidation.StatusCode, userValidation.Message!);
            }

            var normalizedEmail = dto.email.Trim().ToLowerInvariant();
            if (await _buyerRepository.ExistsByEmailAsync(normalizedEmail, excludeBuyerId: null))
            {
                return ServiceResult<BuyerDto>.Fail(ServiceStatusCodes.Conflict, "A buyer with this email already exists.");
            }

            var buyer = _mapper.Map<Buyer>(dto);
            buyer.id = Guid.NewGuid();
            buyer.exporter_user_id = ownerExporterId;
            buyer.name = normalizedName;
            buyer.country = normalizedCountry;
            buyer.email = normalizedEmail;
            buyer.contact_person = string.IsNullOrWhiteSpace(dto.contact_person) ? null : dto.contact_person.Trim();

            await _buyerRepository.AddAsync(buyer);
            await _buyerRepository.SaveChangesAsync();

            return ServiceResult<BuyerDto>.Success(_mapper.Map<BuyerDto>(buyer), ServiceStatusCodes.Created, "Buyer created successfully.");
        }

        public async Task<ServiceResult<PagedResultDto<BuyerDto>>> GetAllAsync(int page = 1, int pageSize = 20, string? search = null)
        {
            var (p, ps) = PaginationHelper.Normalize(page, pageSize);
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return ServiceResult<PagedResultDto<BuyerDto>>.Fail(ServiceStatusCodes.Unauthorized, "Unauthorized.");
            }

            Guid? exporterFilter = currentUser.role == UserRole.Exporter ? currentUser.id : null;
            var (buyers, totalCount) = await _buyerRepository.GetPagedOrderedAsync(p, ps, exporterFilter, search);
            var dtos = _mapper.Map<List<BuyerDto>>(buyers);
            return ServiceResult<PagedResultDto<BuyerDto>>.Success(PaginationHelper.Create(dtos, p, ps, totalCount));
        }

        public async Task<ServiceResult<BuyerDto>> GetByIdAsync(Guid id)
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return ServiceResult<BuyerDto>.Fail(ServiceStatusCodes.Unauthorized, "Unauthorized.");
            }

            var buyer = await _buyerRepository.GetByIdAsync(id, asNoTracking: true);
            if (buyer == null)
            {
                return ServiceResult<BuyerDto>.Fail(ServiceStatusCodes.NotFound, "Buyer not found.");
            }

            if (currentUser.role == UserRole.Exporter && buyer.exporter_user_id != currentUser.id)
            {
                return ServiceResult<BuyerDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: you can only view buyers created by your account.");
            }

            return ServiceResult<BuyerDto>.Success(_mapper.Map<BuyerDto>(buyer));
        }

        public async Task<ServiceResult<BuyerDto>> UpdateAsync(Guid id, UpdateBuyerDto dto)
        {
            var buyer = await _buyerRepository.GetByIdAsync(id, asNoTracking: false);
            if (buyer == null)
            {
                return ServiceResult<BuyerDto>.Fail(ServiceStatusCodes.NotFound, "Buyer not found.");
            }

            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return ServiceResult<BuyerDto>.Fail(ServiceStatusCodes.Unauthorized, "Unauthorized.");
            }
            if (currentUser.role == UserRole.Exporter && buyer.exporter_user_id != currentUser.id)
            {
                return ServiceResult<BuyerDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: you can only update buyers created by your account.");
            }

            var rvCheck = RowVersionHelper.Validate(dto.row_version, buyer.row_version);
            if (!rvCheck.IsValid)
            {
                return ServiceResult<BuyerDto>.Fail(rvCheck.StatusCode, rvCheck.Message!);
            }
            _buyerRepository.SetOriginalRowVersion(buyer, rvCheck.Bytes!);

            var normalizedName = dto.name.Trim();
            var normalizedCountry = dto.country.Trim();
            if (normalizedName.Length < 2)
            {
                return ServiceResult<BuyerDto>.Fail(ServiceStatusCodes.BadRequest, "Buyer name must be at least 2 non-whitespace characters.");
            }
            if (normalizedCountry.Length < 2)
            {
                return ServiceResult<BuyerDto>.Fail(ServiceStatusCodes.BadRequest, "Country must be at least 2 non-whitespace characters.");
            }

            if (dto.user_id != buyer.user_id && currentUser.role != UserRole.Admin)
            {
                return ServiceResult<BuyerDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: only Admin can change or remove a buyer's linked login user.");
            }
            if (dto.exporter_user_id.HasValue && dto.exporter_user_id != buyer.exporter_user_id)
            {
                if (currentUser.role != UserRole.Admin)
                {
                    return ServiceResult<BuyerDto>.Fail(ServiceStatusCodes.Forbidden, "Forbidden: only Admin can reassign a buyer's owning exporter.");
                }
                var exporterCheck = await ValidateExporterOwnerAsync(dto.exporter_user_id.Value);
                if (!exporterCheck.IsSuccess)
                {
                    return ServiceResult<BuyerDto>.Fail(exporterCheck.StatusCode, exporterCheck.Message!);
                }
                buyer.exporter_user_id = dto.exporter_user_id.Value;
            }

            var userValidation = await ValidateLinkedUserAsync(dto.user_id, excludeBuyerId: id);
            if (!userValidation.IsSuccess)
            {
                return ServiceResult<BuyerDto>.Fail(userValidation.StatusCode, userValidation.Message!);
            }

            var normalizedEmail = dto.email.Trim().ToLowerInvariant();
            if (await _buyerRepository.ExistsByEmailAsync(normalizedEmail, excludeBuyerId: id))
            {
                return ServiceResult<BuyerDto>.Fail(ServiceStatusCodes.Conflict, "Another buyer with this email already exists.");
            }

            buyer.user_id = dto.user_id;
            buyer.name = normalizedName;
            buyer.country = normalizedCountry;
            buyer.email = normalizedEmail;
            buyer.contact_person = string.IsNullOrWhiteSpace(dto.contact_person) ? null : dto.contact_person.Trim();

            await _buyerRepository.SaveChangesAsync();

            return ServiceResult<BuyerDto>.Success(_mapper.Map<BuyerDto>(buyer), ServiceStatusCodes.Ok, "Buyer updated successfully.");
        }

        private async Task<ServiceResult<bool>> ValidateLinkedUserAsync(Guid? userId, Guid? excludeBuyerId)
        {
            if (!userId.HasValue)
            {
                return ServiceResult<bool>.Success(true);
            }

            if (userId.Value == Guid.Empty)
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.BadRequest, "Invalid user_id.");
            }

            var linkedUser = await _userRepository.GetByIdAsync(userId.Value, includeProfile: false, asNoTracking: true);
            if (linkedUser == null)
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.NotFound, "Linked user not found.");
            }

            if (linkedUser.role != UserRole.Buyer)
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.BadRequest, "Linked user must have the Buyer role.");
            }

            var alreadyLinked = await _buyerRepository.IsUserLinkedToAnotherBuyerAsync(userId.Value, excludeBuyerId);
            if (alreadyLinked)
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.Conflict, "This user is already linked to another buyer.");
            }

            return ServiceResult<bool>.Success(true);
        }

        private async Task<ServiceResult<bool>> ValidateExporterOwnerAsync(Guid exporterUserId)
        {
            if (exporterUserId == Guid.Empty)
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.BadRequest, "Invalid exporter_user_id.");
            }

            var ownerUser = await _userRepository.GetByIdAsync(exporterUserId, includeProfile: false, asNoTracking: true);
            if (ownerUser == null)
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.NotFound, "Owning exporter user not found.");
            }

            if (ownerUser.role != UserRole.Exporter)
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.BadRequest, "exporter_user_id must belong to a user with the Exporter role.");
            }

            return ServiceResult<bool>.Success(true);
        }
    }
}
