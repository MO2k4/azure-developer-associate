# Cheat Sheet - Implement Secure Azure Solutions

## Key Vault Object Types

| Object | What It Stores | Max Size | Use Case |
|--------|---------------|----------|----------|
| **Secret** | Any byte sequence (strings, connection strings, passwords) | 25 KB | Store connection strings, API keys, passwords |
| **Key** | Cryptographic keys (RSA, EC) | 4096-bit RSA | Encrypt/decrypt data, sign/verify, wrap/unwrap |
| **Certificate** | x509 certificates (built on keys + secrets) | -- | TLS/SSL, code signing, authentication |

### Key Vault Tiers

| Feature | Standard | Premium |
|---------|----------|---------|
| Software-protected keys | Yes | Yes |
| HSM-protected keys | **No** | **Yes** |
| FIPS 140-2 | Level 1 | **Level 2** |

---

## Key Vault Access: Vault Policy vs Azure RBAC

| Feature | Vault Access Policy | Azure RBAC |
|---------|-------------------|------------|
| Scope granularity | Entire vault only | Subscription, RG, vault, or **individual object** |
| Max policies | 1024 per vault | Standard RBAC limits |
| Centralized management | No | Yes (Azure RBAC) |
| Recommended | Legacy | **Yes** |

### Key RBAC Roles

| Role | Permissions |
|------|-------------|
| Key Vault Administrator | Full access (manage + use all objects) |
| Key Vault Secrets **User** | **Read** secrets only |
| Key Vault Secrets **Officer** | Manage secrets (CRUD) |
| Key Vault Crypto **User** | Use keys for crypto operations |
| Key Vault Crypto **Officer** | Manage keys (CRUD) |
| Key Vault Certificates Officer | Manage certificates |
| Key Vault Reader | Read metadata only (NOT values) |

---

## System-Assigned vs User-Assigned Managed Identities

| | System-Assigned | User-Assigned |
|--|----------------|---------------|
| **Created** | With the resource | Independently |
| **Lifecycle** | Deleted with resource | Independent |
| **Sharing** | One resource only | Multiple resources |
| **Count** | One per resource | Multiple per resource |
| **Redeployment** | New identity created | Same identity persists |
| **ARM type** | `"SystemAssigned"` | `"UserAssigned"` |
| **Best for** | Simple, single-resource | Shared access, frequent redeployment |

---

## DefaultAzureCredential Resolution Order

The credential types are tried **in this order** (first success wins):

| Order | Credential | Where It Works |
|-------|-----------|----------------|
| 1 | **EnvironmentCredential** | Anywhere (AZURE_CLIENT_ID, AZURE_TENANT_ID, AZURE_CLIENT_SECRET) |
| 2 | **WorkloadIdentityCredential** | Kubernetes (AKS) |
| 3 | **ManagedIdentityCredential** | Azure-hosted resources (App Service, VM, Functions) |
| 4 | **AzureCliCredential** | Local development (`az login`) |
| 5 | **AzurePowerShellCredential** | Local development (`Connect-AzAccount`) |
| 6 | **AzureDeveloperCliCredential** | Local development (`azd auth login`) |
| 7 | **InteractiveBrowserCredential** | Local (only if explicitly enabled) |

**Key point:** In Azure, it uses managed identity (step 3). Locally, it typically uses Azure CLI (step 4).

---

## App Configuration Key Naming Conventions

- Keys are **case-sensitive**
- Use delimiters: `AppName:Service:Setting` or `AppName/Service/Setting`
- Feature flags are prefixed: `.appconfig.featureflag/FeatureName`
- Labels differentiate environments: `Development`, `Staging`, `Production`
- Null label = default/fallback value

### App Configuration Refresh Pattern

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

## Critical SDK Patterns

```csharp
// Key Vault clients
new SecretClient(new Uri(vaultUri), new DefaultAzureCredential());
new KeyClient(new Uri(vaultUri), new DefaultAzureCredential());
new CertificateClient(new Uri(vaultUri), new DefaultAzureCredential());

// Specify user-assigned managed identity
new DefaultAzureCredential(new DefaultAzureCredentialOptions
{
    ManagedIdentityClientId = "client-id-of-user-assigned-mi"
});

// App Configuration
builder.Configuration.AddAzureAppConfiguration(options =>
{
    options.Connect(connectionString)        // or Connect(new Uri(...), credential)
           .Select(KeyFilter.Any, label)
           .ConfigureRefresh(...)
           .ConfigureKeyVault(...)
           .UseFeatureFlags();
});

// Feature flags
builder.Services.AddFeatureManagement();
await _featureManager.IsEnabledAsync("FeatureName");
```

---

## Secret Rotation CLI Commands

```bash
# View key rotation policy
az keyvault key rotation-policy show --vault-name <v> --name <key>

# Set key rotation policy from file
az keyvault key rotation-policy update --vault-name <v> --name <key> --value @policy.json

# Rotate a key immediately
az keyvault key rotate --vault-name <v> --name <key>

# Create Event Grid subscription for Key Vault events
az eventgrid event-subscription create \
    --name <sub-name> \
    --source-resource-id $(az keyvault show --name <v> --query id -o tsv) \
    --endpoint <function-endpoint> \
    --included-event-types Microsoft.KeyVault.SecretNearExpiry

# List key versions (verify rotation happened)
az keyvault key list-versions --vault-name <v> --name <key>
```

### Rotation Event Types

| Event | Purpose |
|-------|---------|
| `SecretNearExpiry` | Trigger proactive rotation |
| `SecretExpired` | Alert on missed rotation |
| `SecretNewVersionCreated` | Confirm rotation / invalidate cache |
| `KeyNearExpiry` | Trigger key rotation |
| `CertificateNearExpiry` | Trigger certificate renewal |

---

## Secret Caching Patterns

| Pattern | When to Use |
|---------|-------------|
| `IMemoryCache` with 5-15 min TTL | Single-instance apps, simplest approach |
| `IDistributedCache` (Redis) | Multi-instance / scaled-out apps |
| Event Grid cache invalidation | Immediate uptake of rotated secrets |
| No cache (direct calls) | Low-frequency access, < 100 calls/min |

### Throttling Limits

- GET: 2,000 per 10 seconds per vault
- PUT/DELETE: 500 per 10 seconds per vault
- HTTP 429 = throttled; respect `Retry-After` header

### Caching Code Pattern

```csharp
// Cache wrapper for Key Vault secrets
await _cache.GetOrCreateAsync($"kv-{name}", async entry =>
{
    entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15);
    return (await _secretClient.GetSecretAsync(name)).Value.Value;
});
```

---

## Exam Gotchas

1. **Soft delete is mandatory** -- you cannot disable it on new vaults. Retention is 7-90 days (default 90).

2. **Purge protection cannot be disabled** once enabled. It prevents permanent deletion until the retention period expires.

3. **Key Vault Reader role** can read metadata but **NOT** secret/key/certificate **values**. Use **Secrets User** to read values.

4. **Key Vault references in App Service** need only the **Get** permission, not List.

5. **Key Vault references in App Service** do NOT require code changes -- the resolved value is available as a regular app setting or environment variable.

6. **Labels in App Configuration** are case-sensitive. `Production` and `production` are different labels.

7. **Later `.Select()` calls override earlier ones** in App Configuration for matching keys. Load defaults first (null label), then environment-specific values.

8. **`IOptionsSnapshot<T>`** (scoped) reflects dynamic changes. **`IOptions<T>`** (singleton) does NOT update dynamically. Use `IOptionsSnapshot` with App Configuration refresh.

9. **System-assigned identity is deleted** when the resource is deleted. If you redeploy an App Service, you get a new identity and must re-grant permissions.

10. **DefaultAzureCredential** with user-assigned identity requires setting `ManagedIdentityClientId` in `DefaultAzureCredentialOptions`. Without it, it defaults to system-assigned.

11. **App Configuration Key Vault references** require access to BOTH App Configuration AND Key Vault. Missing either permission causes failure.

12. **Sentinel key `refreshAll: true`** refreshes ALL registered configuration values when the sentinel changes. Without `refreshAll`, only the sentinel key itself is refreshed.

13. **`UseAzureAppConfiguration()` middleware** is required for dynamic refresh to work. Without it, configuration values are never re-read.

14. **Double dashes in Key Vault secret names** (`ConnectionStrings--Database`) map to colons (`ConnectionStrings:Database`) when used as .NET configuration keys.

15. **Feature flag filters:** Targeting filter = specific users/groups with rollout %. TimeWindow filter = time-based. Know when to use each.

---

## Quick CLI Reference

```bash
# Key Vault
az keyvault create --name <n> --resource-group <rg> --sku standard
az keyvault secret set --vault-name <v> --name <n> --value <val>
az keyvault secret show --vault-name <v> --name <n>
az keyvault secret list --vault-name <v>
az keyvault secret delete --vault-name <v> --name <n>
az keyvault secret recover --vault-name <v> --name <n>

# Managed Identity
az webapp identity assign --name <app> --resource-group <rg>       # system
az identity create --name <id> --resource-group <rg>                # user
az role assignment create --role "Key Vault Secrets User" --assignee <pid> --scope <kvid>

# App Configuration
az appconfig kv set --name <cfg> --key <k> --value <v> [--label <l>]
az appconfig kv set-keyvault --name <cfg> --key <k> --secret-identifier <uri>
az appconfig feature set --name <cfg> --feature <f>
az appconfig feature enable --name <cfg> --feature <f>
```
