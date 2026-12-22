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

        public string ProviderName => "Local";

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

        public Task<Stream?> OpenReadAsync(string relativePath, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return Task.FromResult<Stream?>(null);
            }

            var fullPath = Path.Combine(_env.ContentRootPath, relativePath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(fullPath))
            {
                return Task.FromResult<Stream?>(null);
            }

            Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            return Task.FromResult<Stream?>(stream);
        }

        public Task DeleteIfExistsAsync(string relativePath, CancellationToken cancellationToken = default)
        {
            if (!string.IsNullOrWhiteSpace(relativePath))
            {
                var fullPath = Path.Combine(_env.ContentRootPath, relativePath.Replace('/', Path.DirectorySeparatorChar));
                if (File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                }
            }

            return Task.CompletedTask;
        }

        public Task<bool> IsHealthyAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var uploadsRoot = Path.Combine(_env.ContentRootPath, "uploads");
                Directory.CreateDirectory(uploadsRoot);
                return Task.FromResult(Directory.Exists(uploadsRoot));
            }
            catch
            {
                return Task.FromResult(false);
            }
        }
    }
}
