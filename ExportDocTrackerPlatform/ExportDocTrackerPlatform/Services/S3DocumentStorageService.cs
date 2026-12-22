using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using ExportDocTrackerPlatform.BLL.Services;
using System.Net;

namespace ExportDocTrackerPlatform.Services
{
    public class S3DocumentStorageService : IDocumentStorageService, IDisposable
    {
        private readonly AmazonS3Client _s3Client;
        private readonly string _bucketName;
        private bool _bucketVerified;

        public S3DocumentStorageService(IConfiguration configuration)
        {
            var section = configuration.GetSection("Storage:S3");
            _bucketName = section["BucketName"] ?? "fabriva-documents";
            var serviceUrl = section["ServiceUrl"];
            var accessKey = section["AccessKey"] ?? string.Empty;
            var secretKey = section["SecretKey"] ?? string.Empty;
            var region = section["Region"] ?? "us-east-1";
            var forcePathStyle = section.GetValue("ForcePathStyle", true);

            var config = new AmazonS3Config
            {
                ForcePathStyle = forcePathStyle
            };

            if (!string.IsNullOrWhiteSpace(serviceUrl))
            {
                config.ServiceURL = serviceUrl;
                config.AuthenticationRegion = region;
            }
            else
            {
                config.RegionEndpoint = RegionEndpoint.GetBySystemName(region);
            }

            var credentials = new BasicAWSCredentials(accessKey, secretKey);
            _s3Client = new AmazonS3Client(credentials, config);
        }

        public string ProviderName => "S3";

        public async Task<string> SavePdfAsync(Guid shipmentId, Guid documentId, Func<Stream> openReadStream)
        {
            await EnsureBucketExistsAsync();

            var key = $"uploads/{shipmentId}/{documentId}.pdf";
            await using var sourceStream = openReadStream();
            var request = new PutObjectRequest
            {
                BucketName = _bucketName,
                Key = key,
                InputStream = sourceStream,
                ContentType = "application/pdf",
                AutoCloseStream = false
            };

            await _s3Client.PutObjectAsync(request);
            return key;
        }

        public async Task<Stream?> OpenReadAsync(string relativePath, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return null;
            }

            var key = relativePath.TrimStart('/');
            try
            {
                using var response = await _s3Client.GetObjectAsync(new GetObjectRequest
                {
                    BucketName = _bucketName,
                    Key = key
                }, cancellationToken);

                var buffer = new MemoryStream();
                await response.ResponseStream.CopyToAsync(buffer, cancellationToken);
                buffer.Position = 0;
                return buffer;
            }
            catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
        }

        public async Task DeleteIfExistsAsync(string relativePath, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return;
            }

            var key = relativePath.TrimStart('/');
            await _s3Client.DeleteObjectAsync(new DeleteObjectRequest
            {
                BucketName = _bucketName,
                Key = key
            }, cancellationToken);
        }

        public async Task<bool> IsHealthyAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                await _s3Client.ListObjectsV2Async(new ListObjectsV2Request
                {
                    BucketName = _bucketName,
                    MaxKeys = 1
                }, cancellationToken);
                return true;
            }
            catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                try
                {
                    await EnsureBucketExistsAsync(cancellationToken);
                    return true;
                }
                catch
                {
                    return false;
                }
            }
            catch
            {
                return false;
            }
        }

        private async Task EnsureBucketExistsAsync(CancellationToken cancellationToken = default)
        {
            if (_bucketVerified)
            {
                return;
            }

            try
            {
                await _s3Client.ListObjectsV2Async(new ListObjectsV2Request
                {
                    BucketName = _bucketName,
                    MaxKeys = 1
                }, cancellationToken);
                _bucketVerified = true;
            }
            catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                try
                {
                    await _s3Client.PutBucketAsync(new PutBucketRequest
                    {
                        BucketName = _bucketName
                    }, cancellationToken);
                    _bucketVerified = true;
                }
                catch (AmazonS3Exception bucketEx) when (bucketEx.StatusCode == HttpStatusCode.Conflict)
                {
                    _bucketVerified = true;
                }
            }
        }

        public void Dispose()
        {
            _s3Client.Dispose();
        }
    }
}
