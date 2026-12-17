namespace ExportDocTrackerPlatform.BLL.Services
{
    public interface IBuyerAccessService
    {
        Task<Guid?> GetLinkedBuyerIdAsync();
        Task<bool> CanCurrentUserAccessBuyerAsync(Guid buyerId);
    }
}
