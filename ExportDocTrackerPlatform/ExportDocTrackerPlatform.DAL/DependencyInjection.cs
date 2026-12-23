using ExportDocTrackerPlatform.DAL.Data;
using ExportDocTrackerPlatform.DAL.EF;
using ExportDocTrackerPlatform.DAL.External;
using ExportDocTrackerPlatform.DAL.Model;
using ExportDocTrackerPlatform.DAL.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ExportDocTrackerPlatform.DAL
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddDataAccess(this IServiceCollection services, string connectionString)
        {
            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(
                    connectionString,
                    sql => sql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName)));

            services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IShipmentRepository, ShipmentRepository>();

            services.AddHttpClient<ILedgerService, LedgerService>((sp, client) =>
            {
                var configuration = sp.GetRequiredService<IConfiguration>();
                var baseUrl = configuration.GetValue<string>("Ledger:GatewayUrl") ?? "http://localhost:5101";
                client.BaseAddress = new Uri(baseUrl);
                client.Timeout = TimeSpan.FromSeconds(5);

                var apiKey = configuration.GetValue<string>("Ledger:ApiKey");
                if (!string.IsNullOrWhiteSpace(apiKey))
                {
                    client.DefaultRequestHeaders.Remove("X-Gateway-Key");
                    client.DefaultRequestHeaders.Add("X-Gateway-Key", apiKey);
                }
            });
            services.AddScoped<IBuyerRepository, BuyerRepository>();
            services.AddScoped<IBankRepository, BankRepository>();
            services.AddScoped<IExportOrderRepository, ExportOrderRepository>();
            services.AddScoped<IDocumentRepository, DocumentRepository>();
            services.AddScoped<ILedgerOutboxRepository, LedgerOutboxRepository>();
            services.AddScoped<IPdfTextExtractor, PdfOcrFallbackTextExtractor>();
            services.AddScoped<IDatabaseHealthChecker, DatabaseHealthChecker>();

            return services;
        }
    }
}
