using ExportDocTrackerPlatform.BLL;
using ExportDocTrackerPlatform.BLL.Services;
using ExportDocTrackerPlatform.Middleware;
using ExportDocTrackerPlatform.Services;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));
    });

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? ["http://localhost:5173"];
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddBusinessLogic(builder.Configuration.GetConnectionString("DefaultConnection")!);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ISessionUserContext, HttpSessionUserContext>();

var storageProvider = builder.Configuration.GetValue<string>("Storage:Provider") ?? "Local";
if (string.Equals(storageProvider, "S3", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddScoped<IDocumentStorageService, S3DocumentStorageService>();
}
else
{
    builder.Services.AddScoped<IDocumentStorageService, LocalDocumentStorageService>();
}

builder.Services.AddHostedService<LedgerOutboxWorker>();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseExceptionHandler();
app.UseCors("FrontendPolicy");
app.UseRateLimiter();
app.UseSession();
app.UseAuthorization();
app.MapControllers();

var allowDemoSeed = app.Environment.IsDevelopment()
    || builder.Configuration.GetValue("Seed:AllowDemoAccounts", false);
var autoMigrate = builder.Configuration.GetValue("Database:AutoMigrate", false);
await app.Services.SeedDatabaseAsync(allowDemoSeed, autoMigrate);

app.Run();
