# Cheat Sheet - Azure App Configuration

## Key Naming Conventions

- Keys are **case-sensitive**
- Use delimiters: `AppName:Service:Setting` or `AppName/Service/Setting`
- Feature flags are prefixed: `.appconfig.featureflag/FeatureName`
- Labels differentiate environments: `Development`, `Staging`, `Production`
- Null label = default/fallback value

## Refresh Pattern

```
1. .Select(KeyFilter.Any, LabelFilter.Null)     -- load defaults
2. .Select(KeyFilter.Any, "Production")          -- override with env-specific
3. .ConfigureRefresh(r => r.Register("Sentinel", refreshAll: true))
4. app.UseAzureAppConfiguration();               -- middleware for refresh
```

**Sentinel key pattern:** Update all config values first, then update sentinel key LAST.

---

## Key Vault Reference Formats

### In App Service Settings
```
@Microsoft.KeyVault(SecretUri=https://vault.vault.azure.net/secrets/name/)
@Microsoft.KeyVault(VaultName=vault;SecretName=name;SecretVersion=abc)
```

### In App Configuration
- Content type: `application/vnd.microsoft.appconfig.keyvaultref+json;charset=utf-8`
- CLI: `az appconfig kv set-keyvault --key "MyKey" --secret-identifier "https://..."`
- Requires credential in `.ConfigureKeyVault(kv => kv.SetCredential(...))`

---

## Feature Flag Filters

| Filter | Description |
|--------|-------------|
| **AlwaysOn** | Always enabled |
| **TimeWindow** | Active during a specified time window |
| **Targeting** | Enabled for specific users, groups, or a percentage |
| **Custom** | Your own filter logic |

---

## SDK Pattern

```csharp
builder.Configuration.AddAzureAppConfiguration(options =>
{
    options.Connect(connectionString)        // or Connect(new Uri(...), credential)
           .Select(KeyFilter.Any, label)
           .ConfigureRefresh(...)
           .ConfigureKeyVault(...)
           .UseFeatureFlags();
});

builder.Services.AddFeatureManagement();
await _featureManager.IsEnabledAsync("FeatureName");
```

---

## Feature Flag CLI Commands

```bash
# Create a feature flag
az appconfig feature set --name <cfg> --feature <flag> --yes

# Enable/disable a feature flag
az appconfig feature enable --name <cfg> --feature <flag> --yes
az appconfig feature disable --name <cfg> --feature <flag> --yes

# Show feature flag details
az appconfig feature show --name <cfg> --feature <flag>

# List all feature flags
az appconfig feature list --name <cfg>

# Delete a feature flag
az appconfig feature delete --name <cfg> --feature <flag> --yes

# Add a filter to a feature flag
az appconfig feature filter add --name <cfg> --feature <flag> \
    --filter-name "Microsoft.Targeting" \
    --filter-parameters Audience='{"DefaultRolloutPercentage":25}'

# List filters on a feature flag
az appconfig feature filter list --name <cfg> --feature <flag>
```

### Feature Flag Built-in Filters

| Filter | Purpose | Key Parameters |
|--------|---------|----------------|
| `Microsoft.Targeting` | User/group/percentage rollout | `Users`, `Groups[].Name`, `Groups[].RolloutPercentage`, `DefaultRolloutPercentage` |
| `Microsoft.TimeWindow` | Time-based activation | `Start`, `End` (ISO 8601) |
| `Microsoft.Percentage` | Random percentage rollout | `Value` (0-100) |

---

## Label Patterns

```bash
# Set key-value with a label
az appconfig kv set --name <cfg> --key <k> --value <v> --label Production --yes

# Query by label
az appconfig kv list --name <cfg> --label Production
az appconfig kv list --name <cfg> --label "v2*"         # wildcard
az appconfig kv list --name <cfg> --label "\0"           # null label only

# Delete by label
az appconfig kv delete --name <cfg> --key <k> --label Staging --yes
```

### Label Loading Order in .NET

```csharp
options.Select(KeyFilter.Any, LabelFilter.Null)        // 1. Load defaults (fallback)
       .Select(KeyFilter.Any, "Production");            // 2. Override with env-specific
// Later .Select() overrides earlier for matching keys
```

---

## Snapshot Commands

```bash
# Create a snapshot
az appconfig snapshot create --name <cfg> --snapshot-name <snap> \
    --filters '{\"key\":\"App:*\",\"label\":\"Production\"}'

# List snapshots
az appconfig snapshot list --name <cfg>

# Show snapshot details
az appconfig snapshot show --name <cfg> --snapshot-name <snap>

# Archive a snapshot
az appconfig snapshot archive --name <cfg> --snapshot-name <snap>

# Recover an archived snapshot
az appconfig snapshot recover --name <cfg> --snapshot-name <snap>
```

---

## Exam Gotchas

1. **Labels are case-sensitive.** `Production` and `production` are different labels.
2. **Later `.Select()` calls override earlier ones** for matching keys. Load defaults first, then environment-specific.
3. **`IOptionsSnapshot<T>`** (scoped) reflects dynamic changes. **`IOptions<T>`** (singleton) does NOT.
4. **`UseAzureAppConfiguration()` middleware** is required for dynamic refresh to work.
5. **Sentinel key `refreshAll: true`** refreshes ALL values when sentinel changes.
6. **App Configuration Key Vault references** require access to BOTH App Configuration AND Key Vault.
7. **Double dashes in Key Vault secret names** (`ConnectionStrings--Database`) map to colons (`ConnectionStrings:Database`).

---

## Quick CLI Reference

```bash
az appconfig create --name <cfg> --resource-group <rg> --location <loc>
az appconfig kv set --name <cfg> --key <k> --value <v> [--label <l>]
az appconfig kv set-keyvault --name <cfg> --key <k> --secret-identifier <uri>
az appconfig feature set --name <cfg> --feature <f>
az appconfig feature enable --name <cfg> --feature <f>
```
