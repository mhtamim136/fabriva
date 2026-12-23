using ExportDocTrackerPlatform.BLL.Mapper;
using ExportDocTrackerPlatform.BLL.Services;
using ExportDocTrackerPlatform.DAL;
using ExportDocTrackerPlatform.DAL.Data;
using Microsoft.Extensions.DependencyInjection;

namespace ExportDocTrackerPlatform.BLL
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddBusinessLogic(this IServiceCollection services, string connectionString)
        {
            services.AddDataAccess(connectionString);
            services.AddAutoMapper(cfg => { }, typeof(ProgramMapper).Assembly);

            services.AddScoped<ICurrentUserService, CurrentUserService>();
            services.AddScoped<IBuyerAccessService, BuyerAccessService>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IShipmentService, ShipmentService>();
            services.AddScoped<IBuyerService, BuyerService>();
            services.AddScoped<ISwiftAdvisoryService, ManualSwiftAdvisoryService>();
            services.AddScoped<IBankService, BankService>();
            services.AddScoped<IExportOrderService, ExportOrderService>();
            services.AddScoped<IDocumentService, DocumentService>();
            services.AddScoped<IDocumentContentValidator, DocumentContentValidator>();
            services.AddSingleton<IReferencePriceAnomalyService, ReferencePriceAnomalyService>();
            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<ILedgerOutboxService, LedgerOutboxService>();
            services.AddScoped<ISystemHealthService, SystemHealthService>();

            return services;
        }

        public static Task SeedDatabaseAsync(this IServiceProvider serviceProvider, bool allowDemoAccounts = false, bool autoMigrate = false) =>
            DataSeeder.SeedAsync(serviceProvider, allowDemoAccounts, autoMigrate);
    }
}
