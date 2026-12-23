using ExportDocTrackerPlatform.BLL;
using ExportDocTrackerPlatform.BLL.Services;
using ExportDocTrackerPlatform.Middleware;
using ExportDocTrackerPlatform.Services;
using Microsoft.AspNetCore.DataProtection;
using System.Net;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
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

var dpKeysPath = builder.Configuration.GetValue<string>("DataProtection:KeysPath")
    ?? Path.Combine(builder.Environment.ContentRootPath, "dp-keys");
Directory.CreateDirectory(dpKeysPath);
builder.Services.AddDataProtection()
    .SetApplicationName("FABRIVA")
    .PersistKeysToFileSystem(new DirectoryInfo(dpKeysPath));
builder.Services.AddSingleton<ISecretProtector, DataProtectionSecretProtector>();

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

var loginPermitPerMinute = builder.Configuration.GetValue("RateLimit:LoginPermitPerMinute", 20);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = loginPermitPerMinute,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

var httpsEnabled = builder.Configuration.GetValue("Https:Enabled", false);
var forwardedEnabled = builder.Configuration.GetValue("ForwardedHeaders:Enabled", true);
if (forwardedEnabled)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = builder.Configuration.GetValue("ForwardedHeaders:ForwardLimit", 1);

        var trustedProxies = builder.Configuration.GetSection("ForwardedHeaders:TrustedProxies").Get<string[]>() ?? [];
        foreach (var proxy in trustedProxies)
        {
            if (IPAddress.TryParse(proxy.Trim(), out var ip))
            {
                options.KnownProxies.Add(ip);
            }
        }

        var trustedNetworks = builder.Configuration.GetSection("ForwardedHeaders:TrustedNetworks").Get<string[]>() ?? [];
        foreach (var network in trustedNetworks)
        {
            if (System.Net.IPNetwork.TryParse(network.Trim(), out var cidr))
            {
                options.KnownIPNetworks.Add(cidr);
            }
        }
    });
}

if (httpsEnabled)
{
    builder.Services.AddHsts(options =>
    {
        options.MaxAge = TimeSpan.FromDays(365);
        options.IncludeSubDomains = true;
    });
}

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = httpsEnabled ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
});

var app = builder.Build();

if (forwardedEnabled)
{
    app.UseForwardedHeaders();
}

if (httpsEnabled)
{
    if (!app.Environment.IsDevelopment())
    {
        app.UseHsts();
    }
    app.UseHttpsRedirection();
}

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
