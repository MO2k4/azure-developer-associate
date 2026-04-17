# Azure App Configuration -- Study Notes

## 1. Overview

Azure App Configuration is a managed service for centralizing application settings and feature flags. It complements Azure Key Vault (which stores secrets) and App Service settings (which are per-app).

**Key benefits:**
- Centralized configuration management
- Dynamic configuration updates without redeployment
- Feature flag management
- Integration with Key Vault for secret references
- Label-based configuration for multiple environments

## 2. Key-Value Pairs

- Fundamental data model: **key-value pairs**
- Keys are case-sensitive and can use any Unicode character
- Keys are commonly organized with a delimiter: `AppName:Service:Setting` or `AppName/Service/Setting`
- Values are Unicode strings
- Each key-value pair has an **optional label** for versioning/environment separation

## 3. Labels

Labels are used to create variants of a key-value pair:

| Key | Label | Value |
|-----|-------|-------|
| ConnectionString | Development | `Server=dev-sql;...` |
| ConnectionString | Staging | `Server=staging-sql;...` |
| ConnectionString | Production | `Server=prod-sql;...` |
| ConnectionString | *(null/empty)* | `Server=default-sql;...` |

- Labels are optional; the default label is `null` (displayed as `(No label)`)
- Use labels to differentiate environments, regions, or versions
- Query by label: `az appconfig kv list --label Production`

## 4. Feature Flags

Feature flags (feature management) allow you to toggle features without redeploying code.

**Components:**
- **Feature flag** -- a key-value pair with a specific schema (prefixed with `.appconfig.featureflag/`)
- **Feature manager** -- application library that handles feature flag lifecycle
- **Feature filter** -- a rule for evaluating whether a feature is on or off

**Built-in filters:**
| Filter | Description |
|--------|-------------|
| **AlwaysOn** | Always enabled |
| **TimeWindow** | Active during a specified time window |
| **Targeting** | Enabled for specific users, groups, or a percentage |
| **Custom** | Your own filter logic |

**Usage in .NET:**
```csharp
// In Program.cs
builder.Configuration.AddAzureAppConfiguration(options =>
{
    options.Connect(connectionString)
           .UseFeatureFlags();
});

builder.Services.AddFeatureManagement();
```

```csharp
// In a controller or service
if (await _featureManager.IsEnabledAsync("Beta"))
{
    // Show beta feature
}
```

## 5. Configuration Refresh and Sentinel Keys

App Configuration supports dynamic refresh -- updating configuration values without restarting the application.

**How it works:**
1. Register a **sentinel key** (a key whose change signals that all configuration should be refreshed)
2. Set a **cache expiration** interval (how often to check for changes)
3. When the sentinel key changes, all registered configuration values are refreshed

**Why a sentinel key?**
- Without it, every key would need to be checked individually (many HTTP requests)
- With a sentinel key, only one key is polled; when it changes, everything refreshes
- This is an **atomic update** pattern -- change all values, then update the sentinel last

```csharp
builder.Configuration.AddAzureAppConfiguration(options =>
{
    options.Connect(connectionString)
           .ConfigureRefresh(refresh =>
           {
               refresh.Register("Settings:Sentinel", refreshAll: true)
                      .SetCacheExpiration(TimeSpan.FromSeconds(30));
           });
});
```

> **Exam Tip:** The sentinel key pattern is a common exam topic. Remember: change all your config values first, then update the sentinel key last. The `refreshAll: true` parameter means all values are refreshed when the sentinel changes.

## 6. Key Vault References in App Configuration

App Configuration can store references to Key Vault secrets instead of the secret values themselves:

- The key-value content type is set to `application/vnd.microsoft.appconfig.keyvaultref+json;charset=utf-8`
- The value contains the Key Vault secret URI
- When the application reads the configuration, the App Configuration SDK automatically resolves the Key Vault reference using the provided credential

```csharp
builder.Configuration.AddAzureAppConfiguration(options =>
{
    options.Connect(connectionString)
           .ConfigureKeyVault(kv =>
           {
               kv.SetCredential(new DefaultAzureCredential());
           });
});
```

> **Exam Tip:** Key Vault references in App Configuration require the application to have access to BOTH App Configuration AND Key Vault. The SDK handles resolving the reference automatically.

## 7. App Configuration vs App Service Settings vs Key Vault

| Feature | App Service Settings | App Configuration | Key Vault |
|---------|---------------------|-------------------|-----------|
| **Purpose** | Per-app settings | Centralized config | Secret storage |
| **Scope** | Single App Service | Multiple apps/services | Multiple apps/services |
| **Dynamic refresh** | Requires restart | Yes (with sentinel) | N/A (versioned) |
| **Feature flags** | No | Yes | No |
| **Labels/environments** | Slot settings | Yes (labels) | No (separate vaults) |
| **Encryption** | Encrypted at rest | Encrypted at rest | HSM-backed (Premium) |
| **Store secrets?** | Yes (less secure) | No (use KV references) | Yes (recommended) |
| **Access control** | App Service access | Azure RBAC | RBAC or access policies |

**Decision guide:**
- **Use Key Vault for:** Secrets, keys, certificates, connection strings with passwords, API keys, encryption keys
- **Use App Configuration for:** Non-secret configuration, feature flags, shared settings across services, labeled environment configs
- **Use App Service settings for:** Simple per-app settings, settings that override appsettings.json, slot-specific settings
- **Use App Configuration + Key Vault references for:** Centralized config where some values are secrets

## 8. CLI Commands

```bash
# App Configuration
az appconfig create --name <config> --resource-group <rg> --location <loc>
az appconfig kv set --name <config> --key <key> --value <value>
az appconfig kv set --name <config> --key <key> --value <value> --label <label>
az appconfig feature set --name <config> --feature <flag>
az appconfig feature enable --name <config> --feature <flag>
```

---

## Feature Flags (Deep Dive)

### Feature Management Library

The `Microsoft.FeatureManagement` library provides a framework for managing feature flags in .NET applications. It integrates with Azure App Configuration but also works standalone with `appsettings.json`.

**NuGet packages:**
- `Microsoft.FeatureManagement` -- core library
- `Microsoft.FeatureManagement.AspNetCore` -- ASP.NET Core integration (middleware, tag helpers, action filters)

**Registration:**
```csharp
// Program.cs
builder.Services.AddFeatureManagement();

// Or with Azure App Configuration
builder.Configuration.AddAzureAppConfiguration(options =>
{
    options.Connect(connectionString)
           .UseFeatureFlags(featureFlagOptions =>
           {
               featureFlagOptions.CacheExpirationInterval = TimeSpan.FromSeconds(30);
           });
});
builder.Services.AddAzureAppConfiguration();
builder.Services.AddFeatureManagement();
```

**Usage patterns:**
```csharp
// 1. Inject IFeatureManager (most common)
public class HomeController : Controller
{
    private readonly IFeatureManager _featureManager;

    public HomeController(IFeatureManager featureManager)
    {
        _featureManager = featureManager;
    }

    public async Task<IActionResult> Index()
    {
        if (await _featureManager.IsEnabledAsync("BetaFeature"))
        {
            return View("BetaIndex");
        }
        return View();
    }
}

// 2. Feature gate attribute (blocks entire action)
[FeatureGate("BetaFeature")]
public IActionResult BetaDashboard() => View();

// 3. Feature tag helper (conditionally render HTML)
// In .cshtml:
// <feature name="BetaFeature">
//     <p>This content is only visible when BetaFeature is enabled.</p>
// </feature>
```

### Feature Filters

Feature filters evaluate conditions to determine whether a feature is enabled. They enable dynamic, context-sensitive feature evaluation.

#### Targeting Filter

The targeting filter enables features for specific users, groups, or a percentage of the overall audience.

```json
{
    "id": "BetaFeature",
    "enabled": true,
    "conditions": {
        "client_filters": [
            {
                "name": "Microsoft.Targeting",
                "parameters": {
                    "Audience": {
                        "Users": [
                            "alice@contoso.com",
                            "bob@contoso.com"
                        ],
                        "Groups": [
                            {
                                "Name": "BetaTesters",
                                "RolloutPercentage": 50
                            },
                            {
                                "Name": "Developers",
                                "RolloutPercentage": 100
                            }
                        ],
                        "DefaultRolloutPercentage": 10
                    }
                }
            }
        ]
    }
}
```

**How targeting works:**
1. Check if the user is in the `Users` list -- if yes, feature is enabled
2. Check if the user is in any `Groups` -- if yes, apply that group's `RolloutPercentage`
3. If not in any group, apply `DefaultRolloutPercentage`
4. Rollout percentages are sticky per user (consistent hashing) -- the same user always gets the same result

**Implementing targeting context:**
```csharp
// Implement ITargetingContextAccessor to provide user context
public class TargetingContextAccessor : ITargetingContextAccessor
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public TargetingContextAccessor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public ValueTask<TargetingContext> GetContextAsync()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        return new ValueTask<TargetingContext>(new TargetingContext
        {
            UserId = user?.Identity?.Name ?? "anonymous",
            Groups = user?.Claims
                .Where(c => c.Type == ClaimTypes.Role)
                .Select(c => c.Value) ?? Enumerable.Empty<string>()
        });
    }
}

// Register in Program.cs
builder.Services.AddSingleton<ITargetingContextAccessor, TargetingContextAccessor>();
builder.Services.AddFeatureManagement()
    .WithTargeting();
```

#### Percentage Rollout Filter (TimeWindow + Percentage)

```json
{
    "id": "NewCheckout",
    "enabled": true,
    "conditions": {
        "client_filters": [
            {
                "name": "Microsoft.Percentage",
                "parameters": {
                    "Value": 25
                }
            }
        ]
    }
}
```

The percentage filter enables a feature for a percentage of all requests. Unlike the targeting filter, it does not guarantee consistency per user (each request is evaluated independently unless you combine it with targeting).

#### Time Window Filter

```json
{
    "id": "HolidaySale",
    "enabled": true,
    "conditions": {
        "client_filters": [
            {
                "name": "Microsoft.TimeWindow",
                "parameters": {
                    "Start": "2026-12-20T00:00:00Z",
                    "End": "2026-12-31T23:59:59Z"
                }
            }
        ]
    }
}
```

Enables a feature only during the specified time window. Omitting `Start` means "from the beginning of time." Omitting `End` means "forever after Start."

#### Custom Filters

Implement `IFeatureFilter` for custom evaluation logic:

```csharp
[FilterAlias("Browser")]
public class BrowserFilter : IFeatureFilter
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public BrowserFilter(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Task<bool> EvaluateAsync(FeatureFilterEvaluationContext context)
    {
        var allowedBrowsers = context.Parameters
            .GetSection("AllowedBrowsers")
            .Get<string[]>() ?? Array.Empty<string>();

        var userAgent = _httpContextAccessor.HttpContext?
            .Request.Headers["User-Agent"].ToString() ?? "";

        return Task.FromResult(
            allowedBrowsers.Any(b => userAgent.Contains(b, StringComparison.OrdinalIgnoreCase)));
    }
}

// Register: builder.Services.AddFeatureManagement().AddFeatureFilter<BrowserFilter>();
```

> **AI-200 Exam Tip:** Know the three built-in filters: **Targeting** (users/groups/percentage with sticky assignment), **TimeWindow** (time-based activation), and **Percentage** (random percentage). The Targeting filter is the most commonly tested because it combines user targeting with gradual rollout.

---

## Labels (Deep Dive)

### Environment Labels

Labels create variants of key-value pairs for different environments without duplicating keys:

```bash
# Set values with environment labels
az appconfig kv set --name <config> --key "App:Database:Host" --value "dev-sql.database.windows.net" --label Development --yes
az appconfig kv set --name <config> --key "App:Database:Host" --value "staging-sql.database.windows.net" --label Staging --yes
az appconfig kv set --name <config> --key "App:Database:Host" --value "prod-sql.database.windows.net" --label Production --yes

# A value with no label serves as the default/fallback
az appconfig kv set --name <config> --key "App:Database:Host" --value "default-sql.database.windows.net" --yes
```

### Loading Labels in .NET

```csharp
builder.Configuration.AddAzureAppConfiguration(options =>
{
    options.Connect(connectionString)
           // Load defaults (no label) first
           .Select(KeyFilter.Any, LabelFilter.Null)
           // Override with environment-specific values
           .Select(KeyFilter.Any, builder.Environment.EnvironmentName);
});
```

**Key rule:** Later `.Select()` calls override earlier ones for matching keys. Load defaults first, then environment-specific overrides.

### Versioning with Labels

Labels can version configuration for deployment strategies:

```bash
# Version-based labels for canary deployments
az appconfig kv set --name <config> --key "App:FeatureUrl" --value "/api/v1/feature" --label "v1.0" --yes
az appconfig kv set --name <config> --key "App:FeatureUrl" --value "/api/v2/feature" --label "v2.0" --yes
```

### Label Filters for Querying

```bash
# List all keys with a specific label
az appconfig kv list --name <config> --label Production

# List all keys matching a label pattern (wildcard)
az appconfig kv list --name <config> --label "v2*"

# List keys with no label
az appconfig kv list --name <config> --label "\0"
```

> **AI-200 Exam Tip:** Labels are case-sensitive. `Production` and `production` are different labels. The null label (no label) is the default/fallback. In CLI, use `\0` to query for the null label.

---

## Configuration Snapshots

Configuration snapshots capture a point-in-time view of your configuration, enabling safe rollback and auditing.

### Creating a Snapshot

```bash
# Create a snapshot of all Production-labeled keys
az appconfig snapshot create \
    --name <config> \
    --snapshot-name "release-2026-04-17" \
    --filters '{\"key\":\"App:*\",\"label\":\"Production\"}'
```

### Snapshot Properties

| Property | Description |
|----------|-------------|
| **Name** | Unique identifier for the snapshot |
| **Status** | `Provisioning`, `Ready`, `Archived`, `Failed` |
| **Filters** | Key and label filters that define which key-values are included |
| **Composition type** | `Key` (default) or `Key_Label` |
| **Retention period** | How long an archived snapshot is retained (default: 30 days) |
| **Size** | Total size of key-values in the snapshot |
| **Created** | Timestamp of creation |

### Using Snapshots

```csharp
// Load configuration from a snapshot
builder.Configuration.AddAzureAppConfiguration(options =>
{
    options.Connect(connectionString)
           .SelectSnapshot("release-2026-04-17");
});
```

### Snapshot Lifecycle

1. **Ready** -- actively usable, counts toward storage quota
2. **Archived** -- soft-deleted, recoverable within retention period
3. **Permanently deleted** -- after retention period expires

> **AI-200 Exam Tip:** Snapshots are immutable once created. They provide a safe rollback point for configuration changes. If a deployment goes wrong, load the previous snapshot to restore known-good configuration.
