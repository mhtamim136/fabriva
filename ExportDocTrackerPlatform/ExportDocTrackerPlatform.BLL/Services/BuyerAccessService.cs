using ExportDocTrackerPlatform.DAL.Model;
using ExportDocTrackerPlatform.DAL.Repositories;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public class BuyerAccessService : IBuyerAccessService
    {
        private readonly IBuyerRepository _buyerRepository;
        private readonly ICurrentUserService _currentUserService;

        public BuyerAccessService(IBuyerRepository buyerRepository, ICurrentUserService currentUserService)
        {
            _buyerRepository = buyerRepository;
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

        public async Task<bool> CanCurrentUserAccessBuyerAsync(Guid buyerId)
        {
            var currentUser = await _currentUserService.GetCurrentUserAsync();
            if (currentUser == null)
            {
                return false;
            }

            if (currentUser.role != UserRole.Buyer)
            {
                return true;
            }

            var linkedBuyerId = await GetLinkedBuyerIdAsync();
            return linkedBuyerId.HasValue && linkedBuyerId.Value == buyerId;
        }
    }
}
