using ExportDocTrackerPlatform.BLL.Services;

namespace ExportDocTrackerPlatform.Services
{
    public class LocalDocumentStorageService : IDocumentStorageService
    {
        private readonly IWebHostEnvironment _env;

        public LocalDocumentStorageService(IWebHostEnvironment env)
        {
            _env = env;
        }

        public async Task<string> SavePdfAsync(Guid shipmentId, Guid documentId, Func<Stream> openReadStream)
        {
            var relativeDir = Path.Combine("uploads", shipmentId.ToString());
            var relativePath = Path.Combine(relativeDir, $"{documentId}.pdf").Replace('\\', '/');
            var absoluteDir = Path.Combine(_env.ContentRootPath, relativeDir);
            var absolutePath = Path.Combine(absoluteDir, $"{documentId}.pdf");

            Directory.CreateDirectory(absoluteDir);

            await using var sourceStream = openReadStream();
            await using var fileStream = new FileStream(absolutePath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await sourceStream.CopyToAsync(fileStream);

            return relativePath;
        }

        public Stream? OpenRead(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return null;
            }

            var fullPath = Path.Combine(_env.ContentRootPath, relativePath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(fullPath))
            {
                return null;
            }

            return new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        }

        public void DeleteIfExists(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return;
            }

            var fullPath = Path.Combine(_env.ContentRootPath, relativePath.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
    }
}
