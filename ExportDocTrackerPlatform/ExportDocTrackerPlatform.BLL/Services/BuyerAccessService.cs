using ExportDocTrackerPlatform.DAL.Model;
using ExportDocTrackerPlatform.DAL.Repositories;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public class BuyerAccessService : IBuyerAccessService
    {
        private readonly IBuyerRepository _buyerRepository;
        private readonly IBankRepository _bankRepository;
        private readonly ICurrentUserService _currentUserService;

        public BuyerAccessService(
            IBuyerRepository buyerRepository,
            IBankRepository bankRepository,
            ICurrentUserService currentUserService)
        {
            _buyerRepository = buyerRepository;
            _bankRepository = bankRepository;
            _currentUserService = currentUserService;
        }

        public async Task<Guid?> GetLinkedBuyerIdAsync()
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null || currentUser.role != UserRole.Buyer)
            {
                return null;
            }

            return await _buyerRepository.GetBuyerIdByUserIdAsync(currentUser.id);
        }

        public async Task<Guid?> GetLinkedBankIdAsync()
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null || currentUser.role != UserRole.Bank)
            {
                return null;
            }

            var bank = await _bankRepository.GetByUserIdAsync(currentUser.id, asNoTracking: true);
            return bank?.id;
        }

        public async Task<bool> CanCurrentUserAccessBuyerAsync(Guid buyerId)
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return false;
            }

            if (currentUser.role == UserRole.Admin)
            {
                return true;
            }

            if (currentUser.role == UserRole.Exporter)
            {
                var buyer = await _buyerRepository.GetByIdAsync(buyerId, asNoTracking: true);
                return buyer != null && buyer.exporter_user_id == currentUser.id;
            }

            if (currentUser.role == UserRole.Bank)
            {
                // Banks only access buyers indirectly via orders assigned to their advising bank.
                return false;
            }

            if (currentUser.role != UserRole.Buyer)
            {
                return false;
            }

            var linkedBuyerId = await GetLinkedBuyerIdAsync();
            return linkedBuyerId.HasValue && linkedBuyerId.Value == buyerId;
        }

        public async Task<bool> CanCurrentUserAccessOrderAsync(ExportOrder order)
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return false;
            }

            switch (currentUser.role)
            {
                case UserRole.Admin:
                    return true;
                case UserRole.Buyer:
                    var linkedBuyerId = await _buyerRepository.GetBuyerIdByUserIdAsync(currentUser.id);
                    return linkedBuyerId.HasValue && linkedBuyerId.Value == order.buyer_id;
                case UserRole.Exporter:
                    return order.exporter_user_id.HasValue && order.exporter_user_id.Value == currentUser.id;
                case UserRole.Bank:
                    if (!order.advising_bank_id.HasValue)
                    {
                        return false;
                    }
                    var bank = await _bankRepository.GetByUserIdAsync(currentUser.id, asNoTracking: true);
                    return bank != null && bank.id == order.advising_bank_id.Value;
                default:
                    return false;
            }
        }

        public async Task<bool> CanCurrentUserMutateOrderAsync(ExportOrder order)
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return false;
            }

            if (currentUser.role == UserRole.Admin)
            {
                return true;
            }

            if (currentUser.role == UserRole.Exporter)
            {
                return order.exporter_user_id.HasValue && order.exporter_user_id.Value == currentUser.id;
            }

            return false;
        }
    }
}
