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
