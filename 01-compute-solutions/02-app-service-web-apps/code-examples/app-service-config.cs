// =============================================================================
// AZ-204 Study Material: Azure App Service Configuration - C# Examples
// =============================================================================

// =============================================================================
// 1. Accessing App Settings and Connection Strings
// =============================================================================

// --- Using IConfiguration (ASP.NET Core - Recommended) ---

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

// In Program.cs (.NET 6+)
var builder = WebApplication.CreateBuilder(args);

// App settings from Azure portal are automatically available via IConfiguration.
// Azure App Service app settings OVERRIDE values in appsettings.json.
// No code changes needed -- the platform injects them as environment variables.

// Access an app setting
string mySetting = builder.Configuration["MyAppSetting"];

// Access a nested setting (use colon separator or GetSection)
string nestedSetting = builder.Configuration["Parent:Child:Setting"];

// Access a connection string
string connectionString = builder.Configuration.GetConnectionString("MyDatabase");
// This reads from the "ConnectionStrings:MyDatabase" configuration key.
// In Azure, connection strings set in the portal are injected with the
// appropriate prefix (SQLAZURECONNSTR_, CUSTOMCONNSTR_, etc.)

var app = builder.Build();
app.Run();


// --- Using Environment Variables Directly ---

// App settings are available as environment variables at runtime.
// On Windows: prefixed with APPSETTINGS_ (but also available without prefix)
// On Linux: set as standard environment variables

public class AppSettingsService
{
    public string GetAppSetting(string key)
    {
        // Direct environment variable access
        return Environment.GetEnvironmentVariable(key);
    }

    public string GetConnectionString(string name)
    {
        // Connection strings are prefixed by type:
        // SQL Server:   SQLCONNSTR_<name>
        // SQL Azure:    SQLAZURECONNSTR_<name>
        // MySQL:        MYSQLCONNSTR_<name>
        // PostgreSQL:   POSTGRESQLCONNSTR_<name>
        // Custom:       CUSTOMCONNSTR_<name>

        return Environment.GetEnvironmentVariable($"SQLAZURECONNSTR_{name}")
            ?? Environment.GetEnvironmentVariable($"CUSTOMCONNSTR_{name}");
    }
}


// --- Using IOptions Pattern (Strongly Typed Configuration) ---

// Define a configuration class
public class MyAppSettings
{
    public string ApiEndpoint { get; set; }
    public string ApiKey { get; set; }
    public int RetryCount { get; set; }
    public bool EnableCaching { get; set; }
}

// In Program.cs, bind configuration to the class
// builder.Services.Configure<MyAppSettings>(
//     builder.Configuration.GetSection("MyApp"));

// Inject and use in a controller or service
using Microsoft.Extensions.Options;

public class MyService
{
    private readonly MyAppSettings _settings;

    public MyService(IOptions<MyAppSettings> options)
    {
        _settings = options.Value;
    }

    public string GetApiEndpoint()
    {
        // This value comes from appsettings.json locally,
        // but is overridden by Azure App Settings in production.
        // In Azure portal, set the key as "MyApp:ApiEndpoint"
        // (colon-separated for nested values, or use double-underscore
        //  "MyApp__ApiEndpoint" on Linux)
        return _settings.ApiEndpoint;
    }
}


// =============================================================================
// 2. Configuring Logging Providers
// =============================================================================

// --- Basic Logging Configuration in Program.cs ---

var builder2 = WebApplication.CreateBuilder(args);

// Clear default providers and add specific ones
builder2.Logging.ClearProviders();
builder2.Logging.AddConsole();       // Writes to stdout (captured by App Service)
builder2.Logging.AddDebug();         // Writes to debug output
builder2.Logging.AddAzureWebAppDiagnostics(); // Azure App Service diagnostics

// Configure log levels
builder2.Logging.AddFilter("Microsoft", LogLevel.Warning);
builder2.Logging.AddFilter("System", LogLevel.Warning);
builder2.Logging.AddFilter("MyApp", LogLevel.Information);


// --- Using Azure App Service Logging Provider ---
// Install NuGet: Microsoft.Extensions.Logging.AzureAppServices

// In Program.cs:
// builder.Services.AddLogging(logging =>
// {
//     logging.AddAzureWebAppDiagnostics();
// });

// Configure Azure logging options
using Microsoft.Extensions.Logging.AzureAppServices;

builder2.Services.Configure<AzureFileLoggerOptions>(options =>
{
    options.FileName = "app-diagnostics-";
    options.FileSizeLimit = 50 * 1024;      // 50 KB per file
    options.RetainedFileCountLimit = 5;      // Keep 5 files
});

builder2.Services.Configure<AzureBlobLoggerOptions>(options =>
{
    options.BlobName = "log.txt";
});


// --- Using ILogger in a Controller ---

using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class WeatherController : ControllerBase
{
    private readonly ILogger<WeatherController> _logger;
    private readonly IConfiguration _configuration;

    public WeatherController(
        ILogger<WeatherController> logger,
        IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;
    }

    [HttpGet]
    public IActionResult Get()
    {
        // These log messages appear in App Service application logs
        // when application logging is enabled in the Azure portal.
        _logger.LogInformation("Weather endpoint called at {Time}", DateTime.UtcNow);

        try
        {
            var apiKey = _configuration["WeatherApi:Key"];
            if (string.IsNullOrEmpty(apiKey))
            {
                _logger.LogWarning("Weather API key is not configured");
                return StatusCode(500, "API key missing");
            }

            _logger.LogDebug("Using API key ending in ...{Suffix}",
                apiKey[^4..]);

            // Simulate getting weather data
            var result = new { Temperature = 22, Condition = "Sunny" };

            _logger.LogInformation("Successfully retrieved weather data: {Temp}C",
                result.Temperature);

            return Ok(result);
        }
        catch (Exception ex)
        {
            // Error-level logs are captured even at the lowest logging verbosity
            _logger.LogError(ex, "Failed to retrieve weather data");
            return StatusCode(500, "Internal server error");
        }
    }
}


// =============================================================================
// 3. Working with IConfiguration in Azure App Service
// =============================================================================

// --- Detecting the runtime environment ---

public class EnvironmentService
{
    private readonly IConfiguration _configuration;

    public EnvironmentService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public bool IsRunningInAzure()
    {
        // WEBSITE_SITE_NAME is set by Azure App Service
        return !string.IsNullOrEmpty(
            Environment.GetEnvironmentVariable("WEBSITE_SITE_NAME"));
    }

    public string GetSlotName()
    {
        // Returns the name of the current deployment slot
        // Returns "Production" for the production slot
        return Environment.GetEnvironmentVariable("WEBSITE_SLOT_NAME")
            ?? "Unknown";
    }

    public string GetInstanceId()
    {
        // Each instance in a scaled-out app has a unique ID
        return Environment.GetEnvironmentVariable("WEBSITE_INSTANCE_ID")
            ?? "local";
    }

    public bool IsRunFromPackage()
    {
        // Check if the app is running from a ZIP package (read-only filesystem)
        var runFromPackage = Environment.GetEnvironmentVariable(
            "WEBSITE_RUN_FROM_PACKAGE");
        return runFromPackage == "1" || Uri.IsWellFormedUriString(
            runFromPackage, UriKind.Absolute);
    }
}


// --- Configuration precedence demonstration ---
// Azure App Service configuration sources (highest to lowest priority):
// 1. Azure App Service app settings (set in portal/CLI)
// 2. Environment variables
// 3. User secrets (Development only)
// 4. appsettings.{Environment}.json
// 5. appsettings.json

// Example: Reading all configuration sources
public class ConfigDiagnosticsController : ControllerBase
{
    private readonly IConfiguration _configuration;

    public ConfigDiagnosticsController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    [HttpGet("config/sources")]
    public IActionResult GetConfigSources()
    {
        // IMPORTANT: Never expose actual config values in production!
        // This is for debugging only.
        var configRoot = _configuration as IConfigurationRoot;
        if (configRoot == null)
            return Ok("Cannot enumerate providers");

        var providers = configRoot.Providers
            .Select(p => p.GetType().Name)
            .ToList();

        return Ok(new
        {
            Providers = providers,
            Environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"),
            SlotName = Environment.GetEnvironmentVariable("WEBSITE_SLOT_NAME"),
            // Show that Azure settings override local ones
            SampleSetting_Value = _configuration["SampleSetting"],
            SampleSetting_Source = "Highest priority provider wins"
        });
    }
}


// =============================================================================
// 4. Reading Client Certificates (TLS Mutual Authentication)
// =============================================================================

using System.Security.Cryptography.X509Certificates;

public class ClientCertificateMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ClientCertificateMiddleware> _logger;

    public ClientCertificateMiddleware(
        RequestDelegate next,
        ILogger<ClientCertificateMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // In Azure App Service, client certificates are forwarded
        // via the X-ARR-ClientCert header (Base64-encoded)
        var certHeader = context.Request.Headers["X-ARR-ClientCert"].FirstOrDefault();

        if (!string.IsNullOrEmpty(certHeader))
        {
            try
            {
                byte[] certBytes = Convert.FromBase64String(certHeader);
                var certificate = new X509Certificate2(certBytes);

                _logger.LogInformation(
                    "Client certificate received. Subject: {Subject}, Thumbprint: {Thumbprint}",
                    certificate.Subject,
                    certificate.Thumbprint);

                // Validate the certificate
                bool isValid = ValidateCertificate(certificate);

                if (!isValid)
                {
                    context.Response.StatusCode = 403;
                    await context.Response.WriteAsync("Invalid client certificate");
                    return;
                }

                // Store certificate info for downstream use
                context.Items["ClientCertificate"] = certificate;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process client certificate");
                context.Response.StatusCode = 403;
                await context.Response.WriteAsync("Certificate processing failed");
                return;
            }
        }

        await _next(context);
    }

    private bool ValidateCertificate(X509Certificate2 certificate)
    {
        // Check if the certificate is not expired
        if (DateTime.UtcNow > certificate.NotAfter ||
            DateTime.UtcNow < certificate.NotBefore)
        {
            return false;
        }

        // Check thumbprint against allowed list
        var allowedThumbprints = new HashSet<string>
        {
            // In production, load these from configuration
            "EXPECTED_THUMBPRINT_HERE"
        };

        return allowedThumbprints.Contains(certificate.Thumbprint);
    }
}
