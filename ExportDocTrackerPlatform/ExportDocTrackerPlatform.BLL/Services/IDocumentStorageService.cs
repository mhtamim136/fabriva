namespace ExportDocTrackerPlatform.BLL.Services
{
    public interface IDocumentStorageService
    {
        string ProviderName { get; }
        Task<string> SavePdfAsync(Guid shipmentId, Guid documentId, Func<Stream> openReadStream);
        Task<Stream?> OpenReadAsync(string relativePath, CancellationToken cancellationToken = default);
        Task DeleteIfExistsAsync(string relativePath, CancellationToken cancellationToken = default);
        Task<bool> IsHealthyAsync(CancellationToken cancellationToken = default);
    }
}
