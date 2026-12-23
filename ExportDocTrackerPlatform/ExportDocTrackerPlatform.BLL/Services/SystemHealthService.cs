using ExportDocTrackerPlatform.BLL.DTOs;
using ExportDocTrackerPlatform.DAL.Data;
using ExportDocTrackerPlatform.DAL.External;
using ExportDocTrackerPlatform.DAL.Repositories;

namespace ExportDocTrackerPlatform.BLL.Services
{
    public class SystemHealthService : ISystemHealthService
    {
        private readonly IDatabaseHealthChecker _dbHealthChecker;
        private readonly IDocumentStorageService _storageService;
        private readonly ILedgerService _ledgerService;
        private readonly ILedgerOutboxRepository _outboxRepository;

        public SystemHealthService(
            IDatabaseHealthChecker dbHealthChecker,
            IDocumentStorageService storageService,
            ILedgerService ledgerService,
            ILedgerOutboxRepository outboxRepository)
        {
            _dbHealthChecker = dbHealthChecker;
            _storageService = storageService;
            _ledgerService = ledgerService;
            _outboxRepository = outboxRepository;
        }

        public async Task<ServiceResult<SystemHealthDto>> GetHealthAsync(CancellationToken cancellationToken = default)
        {
            var dbOk = await _dbHealthChecker.CanConnectAsync(cancellationToken);
            var storageOk = await _storageService.IsHealthyAsync(cancellationToken);
            var ledgerOk = await _ledgerService.CheckHealthAsync(cancellationToken);
            var failedOutboxCount = dbOk ? await _outboxRepository.CountFailedAsync(cancellationToken) : 0;

            var coreHealthy = dbOk && storageOk;
            var overallStatus = !coreHealthy
                ? "Unhealthy"
                : (ledgerOk && failedOutboxCount == 0 ? "Healthy" : "Degraded");

            var dto = new SystemHealthDto
            {
                Status = overallStatus,
                Database = dbOk ? "Healthy" : "Unhealthy",
                Storage = new StorageHealthDto
                {
                    Provider = _storageService.ProviderName,
                    Status = storageOk ? "Healthy" : "Unhealthy"
                },
                Ledger = ledgerOk ? "Healthy" : "Offline",
                FailedOutboxCount = failedOutboxCount,
                CheckedAtUtc = DateTime.UtcNow
            };

            return coreHealthy
                ? ServiceResult<SystemHealthDto>.Success(dto, ServiceStatusCodes.Ok, "System health check completed.")
                : ServiceResult<SystemHealthDto>.Success(dto, ServiceStatusCodes.ServiceUnavailable, "Core dependency unhealthy.");
        }
    }
}
