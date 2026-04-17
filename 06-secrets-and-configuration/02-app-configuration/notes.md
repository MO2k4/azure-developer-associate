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
