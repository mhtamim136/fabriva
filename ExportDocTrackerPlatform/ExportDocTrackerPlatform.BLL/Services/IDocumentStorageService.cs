namespace ExportDocTrackerPlatform.BLL.Services
{
    public interface IDocumentStorageService
    {
        Task<string> SavePdfAsync(Guid shipmentId, Guid documentId, Func<Stream> openReadStream);
        Stream? OpenRead(string relativePath);
        void DeleteIfExists(string relativePath);
    }
}
