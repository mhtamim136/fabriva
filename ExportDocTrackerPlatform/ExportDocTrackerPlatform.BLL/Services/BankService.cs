using AutoMapper;
using ExportDocTrackerPlatform.BLL.DTOs;
using ExportDocTrackerPlatform.BLL.DTOs.Banks;
using ExportDocTrackerPlatform.DAL.Model;
using ExportDocTrackerPlatform.DAL.Repositories;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public class BankService : IBankService
    {
        private readonly IBankRepository _bankRepository;
        private readonly IUserRepository _userRepository;
        private readonly ISwiftAdvisoryService _swiftService;
        private readonly IMapper _mapper;

        public BankService(
            IBankRepository bankRepository,
            IUserRepository userRepository,
            ISwiftAdvisoryService swiftService,
            IMapper mapper)
        {
            _bankRepository = bankRepository;
            _userRepository = userRepository;
            _swiftService = swiftService;
            _mapper = mapper;
        }

        public async Task<ServiceResult<BankDto>> CreateAsync(CreateBankDto dto)
        {
            var normalizedName = dto.name.Trim();
            if (normalizedName.Length < 2)
            {
                return ServiceResult<BankDto>.Fail(ServiceStatusCodes.BadRequest, "Bank name must be at least 2 non-whitespace characters.");
            }

            if (!dto.bank_type.HasValue || !Enum.IsDefined(typeof(BankType), dto.bank_type.Value))
            {
                return ServiceResult<BankDto>.Fail(ServiceStatusCodes.BadRequest, "Invalid bank_type. Allowed values: AdvisingDomestic, IssuingForeign.");
            }

            var normalizedBic = _swiftService.NormalizeBic(dto.swift_bic);
            if (!_swiftService.IsValidBicFormat(normalizedBic))
            {
                return ServiceResult<BankDto>.Fail(ServiceStatusCodes.BadRequest, "Invalid SWIFT BIC format (expected 8 or 11 alphanumeric characters, e.g., BHTBBD00XXX).");
            }

            if (await _bankRepository.ExistsBySwiftBicAsync(normalizedBic))
            {
                return ServiceResult<BankDto>.Fail(ServiceStatusCodes.Conflict, "A bank with this SWIFT BIC already exists.");
            }

            var userValidation = await ValidateLinkedUserAsync(dto.user_id, dto.bank_type.Value, excludeBankId: null);
            if (!userValidation.IsSuccess)
            {
                return ServiceResult<BankDto>.Fail(userValidation.StatusCode, userValidation.Message!);
            }

            var bank = _mapper.Map<Bank>(dto);
            bank.id = Guid.NewGuid();
            bank.name = normalizedName;
            bank.swift_bic = normalizedBic;
            bank.country = dto.country.Trim();
            bank.bank_type = dto.bank_type.Value;

            await _bankRepository.AddAsync(bank);
            await _bankRepository.SaveChangesAsync();

            return ServiceResult<BankDto>.Success(_mapper.Map<BankDto>(bank), ServiceStatusCodes.Created, "Bank registered successfully.");
        }

        public async Task<ServiceResult<PagedResultDto<BankDto>>> GetAllAsync(int page = 1, int pageSize = 20)
        {
            var (p, ps) = PaginationHelper.Normalize(page, pageSize);
            var (banks, totalCount) = await _bankRepository.GetPagedAsync(p, ps);
            var dtos = _mapper.Map<List<BankDto>>(banks);
            return ServiceResult<PagedResultDto<BankDto>>.Success(PaginationHelper.Create(dtos, p, ps, totalCount));
        }

        public async Task<ServiceResult<BankDto>> GetByIdAsync(Guid id)
        {
            var bank = await _bankRepository.GetByIdAsync(id, asNoTracking: true);
            if (bank == null)
            {
                return ServiceResult<BankDto>.Fail(ServiceStatusCodes.NotFound, "Bank not found.");
            }

            return ServiceResult<BankDto>.Success(_mapper.Map<BankDto>(bank));
        }

        public async Task<ServiceResult<BankDto>> UpdateAsync(Guid id, UpdateBankDto dto)
        {
            var bank = await _bankRepository.GetByIdAsync(id, asNoTracking: false);
            if (bank == null)
            {
                return ServiceResult<BankDto>.Fail(ServiceStatusCodes.NotFound, "Bank not found.");
            }

            var rvCheck = RowVersionHelper.Validate(dto.row_version, bank.row_version);
            if (!rvCheck.IsValid)
            {
                return ServiceResult<BankDto>.Fail(rvCheck.StatusCode, rvCheck.Message!);
            }
            _bankRepository.SetOriginalRowVersion(bank, rvCheck.Bytes!);

            var normalizedName = dto.name.Trim();
            if (normalizedName.Length < 2)
            {
                return ServiceResult<BankDto>.Fail(ServiceStatusCodes.BadRequest, "Bank name must be at least 2 non-whitespace characters.");
            }

            if (!dto.bank_type.HasValue || !Enum.IsDefined(typeof(BankType), dto.bank_type.Value))
            {
                return ServiceResult<BankDto>.Fail(ServiceStatusCodes.BadRequest, "Invalid bank_type.");
            }

            var normalizedBic = _swiftService.NormalizeBic(dto.swift_bic);
            if (!_swiftService.IsValidBicFormat(normalizedBic))
            {
                return ServiceResult<BankDto>.Fail(ServiceStatusCodes.BadRequest, "Invalid SWIFT BIC format.");
            }

            if (await _bankRepository.ExistsBySwiftBicAsync(normalizedBic, excludeBankId: id))
            {
                return ServiceResult<BankDto>.Fail(ServiceStatusCodes.Conflict, "A bank with this SWIFT BIC already exists.");
            }

            var userValidation = await ValidateLinkedUserAsync(dto.user_id, dto.bank_type.Value, excludeBankId: id);
            if (!userValidation.IsSuccess)
            {
                return ServiceResult<BankDto>.Fail(userValidation.StatusCode, userValidation.Message!);
            }

            bank.user_id = dto.user_id;
            bank.name = normalizedName;
            bank.swift_bic = normalizedBic;
            bank.country = dto.country.Trim();
            bank.bank_type = dto.bank_type.Value;

            await _bankRepository.SaveChangesAsync();

            return ServiceResult<BankDto>.Success(_mapper.Map<BankDto>(bank), ServiceStatusCodes.Ok, "Bank updated successfully.");
        }

        private async Task<ServiceResult<bool>> ValidateLinkedUserAsync(Guid? userId, BankType bankType, Guid? excludeBankId)
        {
            if (!userId.HasValue)
            {
                return ServiceResult<bool>.Success(true);
            }

            if (bankType == BankType.IssuingForeign)
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.BadRequest, "Foreign issuing banks cannot be linked to a domestic login user.");
            }

            if (userId.Value == Guid.Empty)
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.BadRequest, "Invalid user_id.");
            }

            var linkedUser = await _userRepository.GetByIdAsync(userId.Value, asNoTracking: true);
            if (linkedUser == null)
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.NotFound, "Linked user not found.");
            }

            if (linkedUser.role != UserRole.Bank)
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.BadRequest, "Linked user must have the Bank role.");
            }

            if (await _bankRepository.ExistsByUserIdAsync(userId.Value, excludeBankId))
            {
                return ServiceResult<bool>.Fail(ServiceStatusCodes.Conflict, "This user is already linked to another bank.");
            }

            return ServiceResult<bool>.Success(true);
        }
    }
}
