// =============================================================================
// Azure App Configuration Examples - AZ-204 Exam Code Examples
// =============================================================================
// NuGet Packages Required:
//   Microsoft.Azure.AppConfiguration.AspNetCore
//   Microsoft.Extensions.Configuration.AzureAppConfiguration
//   Microsoft.FeatureManagement.AspNetCore
//   Azure.Identity
// =============================================================================

using Azure.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.AzureAppConfiguration;
using Microsoft.FeatureManagement;
using Microsoft.FeatureManagement.FeatureFilters;
using System;
using System.Threading.Tasks;

namespace AZ204.Security.AppConfigurationExamples
{
    // =========================================================================
    // 1. READING CONFIGURATION FROM APP CONFIGURATION
    // =========================================================================
    public class BasicConfiguration
    {
        // --- Connect using connection string ---
        public static void ConnectWithConnectionString()
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add App Configuration as a configuration source
            string connectionString = builder.Configuration.GetConnectionString("AppConfig");

            builder.Configuration.AddAzureAppConfiguration(connectionString);

            var app = builder.Build();

            // Read configuration values
            string value = app.Configuration["MyApp:Settings:Message"];
            Console.WriteLine($"Message: {value}");
        }

        // --- Connect using managed identity (recommended for production) ---
        public static void ConnectWithManagedIdentity()
        {
            var builder = WebApplication.CreateBuilder(args);

            string endpoint = builder.Configuration["AppConfig:Endpoint"];
            // e.g., "https://myappconfig.azconfig.io"

            builder.Configuration.AddAzureAppConfiguration(options =>
            {
                options.Connect(new Uri(endpoint), new DefaultAzureCredential());
            });

            var app = builder.Build();
        }

        // --- Select specific keys and labels ---
        public static void SelectKeysAndLabels()
        {
            var builder = WebApplication.CreateBuilder(args);
            string connectionString = builder.Configuration.GetConnectionString("AppConfig");
            string environment = builder.Environment.EnvironmentName; // e.g., "Development"

            builder.Configuration.AddAzureAppConfiguration(options =>
            {
                options.Connect(connectionString)
                       // Select all keys with no label (default/fallback values)
                       .Select(KeyFilter.Any, LabelFilter.Null)
                       // Then override with environment-specific values
                       .Select(KeyFilter.Any, environment)
                       // Select only keys starting with "MyApp:"
                       .Select("MyApp:*", LabelFilter.Null)
                       .Select("MyApp:*", environment);

                // IMPORTANT: Later .Select() calls override earlier ones for
                // matching keys. So environment-specific values take precedence.
            });
        }

        // --- Trim key prefixes ---
        public static void TrimKeyPrefixes()
        {
            var builder = WebApplication.CreateBuilder(args);
            string connectionString = builder.Configuration.GetConnectionString("AppConfig");

            builder.Configuration.AddAzureAppConfiguration(options =>
            {
                options.Connect(connectionString)
                       .Select("MyApp:*")
                       // Trim "MyApp:" prefix so "MyApp:Settings:Color" becomes "Settings:Color"
                       .TrimKeyPrefix("MyApp:");
            });
        }
    }

    // =========================================================================
    // 2. USING LABELS FOR DIFFERENT ENVIRONMENTS
    // =========================================================================
    //
    // In App Configuration, set up key-value pairs like this:
    //
    // Key                        | Label        | Value
    // ----------------------------------------------------------------
    // MyApp:Settings:Color       | (no label)   | white
    // MyApp:Settings:Color       | Development  | green
    // MyApp:Settings:Color       | Staging      | yellow
    // MyApp:Settings:Color       | Production   | blue
    // MyApp:Settings:FontSize    | (no label)   | 14
    // MyApp:Settings:FontSize    | Production   | 16
    //
    // When loading with .Select(KeyFilter.Any, "Production"):
    //   - MyApp:Settings:Color = "blue" (Production label overrides default)
    //   - MyApp:Settings:FontSize = "16" (Production label overrides default)
    //
    // When loading with .Select(KeyFilter.Any, "Development"):
    //   - MyApp:Settings:Color = "green"
    //   - MyApp:Settings:FontSize = "14" (falls back to no-label default)
    //
    // =========================================================================

    public class EnvironmentConfiguration
    {
        public static void LoadEnvironmentConfig()
        {
            var builder = WebApplication.CreateBuilder(args);
            string connectionString = builder.Configuration.GetConnectionString("AppConfig");
            string env = builder.Environment.EnvironmentName;

            builder.Configuration.AddAzureAppConfiguration(options =>
            {
                options.Connect(connectionString)
                       // Load defaults first (no label)
                       .Select(KeyFilter.Any, LabelFilter.Null)
                       // Override with environment-specific values
                       .Select(KeyFilter.Any, env);
            });
        }
    }

    // =========================================================================
    // 3. FEATURE FLAG MANAGEMENT
    // =========================================================================
    public class FeatureFlagExamples
    {
        // --- Configure feature flags in Program.cs ---
        public static void ConfigureFeatureFlags()
        {
            var builder = WebApplication.CreateBuilder(args);
            string connectionString = builder.Configuration.GetConnectionString("AppConfig");

            // Load feature flags from App Configuration
            builder.Configuration.AddAzureAppConfiguration(options =>
            {
                options.Connect(connectionString)
                       .UseFeatureFlags(featureFlagOptions =>
                       {
                           // Optional: only load flags with specific prefix
                           featureFlagOptions.Select(KeyFilter.Any, LabelFilter.Null);

                           // Set cache expiration for feature flags
                           featureFlagOptions.CacheExpirationInterval = TimeSpan.FromSeconds(30);
                       });
            });

            // Add feature management services
            builder.Services.AddFeatureManagement()
                // Add built-in filters
                .AddFeatureFilter<TimeWindowFilter>()
                .AddFeatureFilter<TargetingFilter>();

            // Add Azure App Configuration middleware for dynamic refresh
            builder.Services.AddAzureAppConfiguration();

            var app = builder.Build();

            // Use middleware to refresh configuration
            app.UseAzureAppConfiguration();
        }

        // --- Use feature flags in a controller ---
        // [ApiController]
        // [Route("api/[controller]")]
        // public class ProductsController : ControllerBase
        // {
        //     private readonly IFeatureManager _featureManager;
        //
        //     public ProductsController(IFeatureManager featureManager)
        //     {
        //         _featureManager = featureManager;
        //     }
        //
        //     [HttpGet]
        //     public async Task<IActionResult> GetProducts()
        //     {
        //         var products = GetBaseProducts();
        //
        //         // Check if feature is enabled
        //         if (await _featureManager.IsEnabledAsync("EnhancedSearch"))
        //         {
        //             // Show enhanced search functionality
        //             products = await ApplyEnhancedSearch(products);
        //         }
        //
        //         return Ok(products);
        //     }
        // }
    }

    // --- Feature flags in Razor views ---
    //
    // In _ViewImports.cshtml:
    //   @addTagHelper *, Microsoft.FeatureManagement.AspNetCore
    //
    // In a Razor view:
    //   <feature name="Beta">
    //       <div class="beta-banner">You are using the beta version!</div>
    //   </feature>
    //
    //   <feature name="Beta" negate="true">
    //       <div>Standard version</div>
    //   </feature>
    //

    // --- Feature flag with targeting filter ---
    //
    // In App Configuration, configure a feature flag "BetaDashboard" with
    // a Targeting filter:
    //   - Users: ["alice@contoso.com", "bob@contoso.com"]
    //   - Groups: [{ "Name": "BetaTesters", "RolloutPercentage": 50 }]
    //   - DefaultRolloutPercentage: 10
    //
    // This means:
    //   - alice and bob ALWAYS see the feature
    //   - 50% of BetaTesters group sees the feature
    //   - 10% of everyone else sees the feature

    // --- Feature flag with time window filter ---
    //
    // Configure "HolidaySale" feature with TimeWindow filter:
    //   - Start: "2026-12-20T00:00:00Z"
    //   - End: "2026-12-26T00:00:00Z"
    //
    // Feature is only enabled during the specified time window.
    //

    // =========================================================================
    // 4. DYNAMIC CONFIGURATION REFRESH WITH SENTINEL KEYS
    // =========================================================================
    public class DynamicRefreshExamples
    {
        // --- Configure refresh with sentinel key ---
        public static void ConfigureRefreshWithSentinel()
        {
            var builder = WebApplication.CreateBuilder(args);
            string connectionString = builder.Configuration.GetConnectionString("AppConfig");

            builder.Configuration.AddAzureAppConfiguration(options =>
            {
                options.Connect(connectionString)
                       .Select(KeyFilter.Any, LabelFilter.Null)
                       .ConfigureRefresh(refresh =>
                       {
                           // Register the sentinel key
                           // refreshAll: true means ALL config values are refreshed
                           // when this key changes
                           refresh.Register("Settings:Sentinel", refreshAll: true)

                                  // How often to check for changes (default is 30 seconds)
                                  .SetCacheExpiration(TimeSpan.FromSeconds(30));

                           // You can also register individual keys to watch
                           // refresh.Register("Settings:Color", refreshAll: false);
                       });
            });

            // IMPORTANT: Add the middleware to trigger refresh checks
            builder.Services.AddAzureAppConfiguration();

            var app = builder.Build();

            // This middleware checks for sentinel key changes on each request
            // (respecting the cache expiration interval)
            app.UseAzureAppConfiguration();
        }

        // --- How the sentinel pattern works ---
        //
        // Step 1: Update individual configuration values:
        //   az appconfig kv set --name myAppConfig --key Settings:Color --value red
        //   az appconfig kv set --name myAppConfig --key Settings:FontSize --value 18
        //
        // Step 2: Update the sentinel key LAST to trigger refresh:
        //   az appconfig kv set --name myAppConfig --key Settings:Sentinel --value "v2"
        //
        // The application polls only the sentinel key. When it detects a change,
        // it reloads ALL registered configuration values in one batch.
        // This ensures atomic configuration updates.
        //

        // --- Using IOptionsSnapshot for dynamic values ---
        //
        // Register settings class:
        //   builder.Services.Configure<AppSettings>(builder.Configuration.GetSection("Settings"));
        //
        // Use IOptionsSnapshot in a controller (scoped, refreshed per request):
        //
        // public class HomeController : Controller
        // {
        //     private readonly AppSettings _settings;
        //
        //     public HomeController(IOptionsSnapshot<AppSettings> options)
        //     {
        //         _settings = options.Value;
        //     }
        //
        //     public IActionResult Index()
        //     {
        //         ViewData["Color"] = _settings.Color;
        //         return View();
        //     }
        // }
        //
        // public class AppSettings
        // {
        //     public string Color { get; set; }
        //     public int FontSize { get; set; }
        // }
        //
    }

    // =========================================================================
    // 5. KEY VAULT REFERENCES IN APP CONFIGURATION
    // =========================================================================
    public class KeyVaultReferenceExamples
    {
        // --- Configure App Configuration with Key Vault references ---
        public static void ConfigureKeyVaultReferences()
        {
            var builder = WebApplication.CreateBuilder(args);
            string connectionString = builder.Configuration.GetConnectionString("AppConfig");

            builder.Configuration.AddAzureAppConfiguration(options =>
            {
                options.Connect(connectionString)
                       .Select(KeyFilter.Any, LabelFilter.Null)

                       // Configure Key Vault integration
                       .ConfigureKeyVault(kv =>
                       {
                           // Provide credential to access Key Vault
                           kv.SetCredential(new DefaultAzureCredential());

                           // Optional: Register specific Key Vault instances
                           // Useful when keys are in different vaults
                           // kv.Register(new Uri("https://vault1.vault.azure.net/"));
                           // kv.Register(new Uri("https://vault2.vault.azure.net/"));
                       });
            });
        }

        // --- How Key Vault references work in App Configuration ---
        //
        // In App Configuration, create a Key Vault reference:
        //
        //   Key:         "MyApp:DatabasePassword"
        //   Content Type: application/vnd.microsoft.appconfig.keyvaultref+json;charset=utf-8
        //   Value:       {"uri":"https://myvault.vault.azure.net/secrets/DbPassword"}
        //
        // Using Azure CLI:
        //   az appconfig kv set-keyvault \
        //       --name myAppConfig \
        //       --key "MyApp:DatabasePassword" \
        //       --secret-identifier "https://myvault.vault.azure.net/secrets/DbPassword"
        //
        // When the application loads configuration:
        //   1. App Configuration SDK sees the Key Vault reference content type
        //   2. Uses the configured credential to fetch the secret from Key Vault
        //   3. Returns the resolved secret value as a normal configuration value
        //
        // In code, you read it like any other setting:
        //   string password = configuration["MyApp:DatabasePassword"];
        //   // Returns the actual secret value from Key Vault, NOT the reference URI
        //

        // --- Requirements for Key Vault references ---
        //
        // The application identity needs:
        //   1. Read access to App Configuration (App Configuration Data Reader role)
        //   2. Read access to Key Vault secrets (Key Vault Secrets User role)
        //
        // Both permissions are required. If either is missing, the configuration
        // load will fail.
        //
    }

    // =========================================================================
    // 6. CONSOLE APPLICATION EXAMPLE (NON-ASP.NET)
    // =========================================================================
    public class ConsoleAppExample
    {
        public static async Task Main(string[] args)
        {
            // Build configuration
            var configBuilder = new ConfigurationBuilder();

            configBuilder.AddAzureAppConfiguration(options =>
            {
                options.Connect("Endpoint=https://myappconfig.azconfig.io;Id=xxx;Secret=yyy")
                       .Select(KeyFilter.Any, LabelFilter.Null)
                       .Select(KeyFilter.Any, "Production")
                       .ConfigureKeyVault(kv =>
                       {
                           kv.SetCredential(new DefaultAzureCredential());
                       })
                       .UseFeatureFlags();
            });

            IConfigurationRoot configuration = configBuilder.Build();

            // Read values
            string message = configuration["MyApp:Settings:Message"];
            Console.WriteLine($"Message: {message}");

            // Feature flags in console apps require manual setup
            var services = new ServiceCollection();
            services.AddSingleton<IConfiguration>(configuration);
            services.AddFeatureManagement();

            var serviceProvider = services.BuildServiceProvider();
            var featureManager = serviceProvider.GetRequiredService<IFeatureManager>();

            if (await featureManager.IsEnabledAsync("NewAlgorithm"))
            {
                Console.WriteLine("Using new algorithm");
            }
        }
    }

    // =========================================================================
    // 7. AZURE CLI - APP CONFIGURATION COMMANDS
    // =========================================================================
    //
    // Create App Configuration store:
    //   az appconfig create --name myAppConfig --resource-group myRG --location eastus --sku Standard
    //
    // Set key-value pair:
    //   az appconfig kv set --name myAppConfig --key "MyApp:Color" --value "blue"
    //
    // Set key-value with label:
    //   az appconfig kv set --name myAppConfig --key "MyApp:Color" --value "green" --label Development
    //
    // Set Key Vault reference:
    //   az appconfig kv set-keyvault --name myAppConfig \
    //       --key "MyApp:Secret" \
    //       --secret-identifier "https://myvault.vault.azure.net/secrets/MySecret"
    //
    // List key-values:
    //   az appconfig kv list --name myAppConfig
    //   az appconfig kv list --name myAppConfig --label Production
    //
    // Feature flags:
    //   az appconfig feature set --name myAppConfig --feature Beta
    //   az appconfig feature enable --name myAppConfig --feature Beta
    //   az appconfig feature disable --name myAppConfig --feature Beta
    //   az appconfig feature list --name myAppConfig
    //
    // Delete key-value:
    //   az appconfig kv delete --name myAppConfig --key "MyApp:Color"
    //
    // =========================================================================
}
