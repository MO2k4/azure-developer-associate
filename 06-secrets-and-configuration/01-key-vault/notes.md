# Implement Secure Azure Solutions - Study Notes

## 1. Azure Key Vault

### 1.1 Overview

Azure Key Vault is a cloud service for securely storing and accessing secrets, keys, and certificates. It solves the problem of storing sensitive data in application code or configuration files.

**Two service tiers:**

| Feature | Standard | Premium |
|---------|----------|---------|
| Software-protected keys | Yes | Yes |
| HSM-protected keys | No | Yes |
| Price | Lower | Higher |
| FIPS 140-2 Level | Level 1 | Level 2 (HSM) |

> **Exam Tip:** If a question mentions HSM (Hardware Security Module) or FIPS 140-2 Level 2, the answer requires the **Premium** tier.

### 1.2 Object Types

Key Vault manages three types of objects:

#### Keys
- Cryptographic keys used for encryption, decryption, signing, and verification
- Support RSA and EC (Elliptic Curve) key types
- Can be software-protected (Standard tier) or HSM-protected (Premium tier)
- Used with Azure services like Azure Storage encryption, Azure Disk Encryption
- Support key rotation policies (automatic rotation)
- Operations: encrypt, decrypt, sign, verify, wrap, unwrap

#### Secrets
- Any sequence of bytes under 25KB (strings, connection strings, passwords, API keys)
- Stored as octet streams with a content type for interpretation
- Versioned -- each update creates a new version
- Can have activation and expiration dates
- Examples: storage account keys, connection strings, passwords, API keys

#### Certificates
- Built on top of keys and secrets
- Manages x509 certificate lifecycle
- Can be self-signed or CA-signed
- Supports automatic renewal with integrated CAs (DigiCert, GlobalSign)
- When a certificate is created, Key Vault also creates a key and secret with the same name
- Certificate policy controls issuance and lifecycle

### 1.3 Access Models

Key Vault supports two authorization systems:

#### Vault Access Policy (Legacy)
- Configured per Key Vault
- Grants permissions to a security principal (user, group, service principal, managed identity)
- Permissions are granted for keys, secrets, and certificates separately
- All-or-nothing at the vault level -- cannot scope to individual secrets
- Maximum of 1024 access policies per vault

#### Azure RBAC (Recommended)
- Uses Azure role-based access control
- Can scope permissions at individual key, secret, or certificate level
- Built-in roles:
  - **Key Vault Administrator** -- full access to all objects
  - **Key Vault Secrets Officer** -- manage secrets (CRUD)
  - **Key Vault Secrets User** -- read secrets only
  - **Key Vault Certificates Officer** -- manage certificates
  - **Key Vault Crypto Officer** -- manage keys
  - **Key Vault Crypto User** -- use keys for crypto operations
  - **Key Vault Reader** -- read metadata only (not values)
- Preferred for new deployments

> **Exam Tip:** If the question asks about granting access to a *specific* secret or key (not the whole vault), the answer is **Azure RBAC** because vault access policies apply to the entire vault.

### 1.4 Soft Delete and Purge Protection

#### Soft Delete
- **Enabled by default** (mandatory since February 2025)
- Deleted objects are retained for a configurable retention period (7-90 days, default 90)
- Deleted objects can be recovered during the retention period
- Deleted vault names cannot be reused until the retention period expires

#### Purge Protection
- **Optional** but recommended
- When enabled, deleted objects **cannot** be permanently purged during the retention period
- Even an administrator cannot bypass purge protection
- Must wait for the retention period to expire

> **Exam Tip:** If a question mentions compliance requirements or preventing accidental permanent deletion, the answer involves enabling **purge protection**.

### 1.5 Key Rotation

- Key Vault supports automated key rotation policies
- Configure rotation interval (e.g., every 90 days)
- Event Grid integration notifies when keys are near expiration
- `Near Expiry` event fires 30 days before expiration by default
- Use Azure Event Grid + Azure Functions for custom rotation logic

### 1.6 Backup and Restore

- Backup is per-object (individual key, secret, or certificate)
- Backup can only be restored to a vault in the **same subscription** and **same Azure geography**
- Backups are encrypted and can only be decrypted by Azure Key Vault
- There is no full-vault backup/restore operation
- Use `az keyvault key backup`, `az keyvault secret backup`, etc.

### 1.7 Networking

- By default, Key Vault is accessible from all networks
- Can restrict with:
  - **Service endpoints** -- restrict to specific VNets/subnets
  - **Private endpoints** -- access over private IP within your VNet
  - **Firewall rules** -- restrict to specific IP ranges
  - **Trusted services bypass** -- allow Microsoft services even when firewall is on

---

## 2. Key Vault Authentication

### 2.1 DefaultAzureCredential

`DefaultAzureCredential` from the `Azure.Identity` library is the **recommended** way to authenticate to Key Vault and other Azure services. It tries multiple credential types in order (see Cheat Sheet for the full resolution order).

```
// NuGet packages:
// Azure.Identity
// Azure.Security.KeyVault.Secrets

var client = new SecretClient(
    new Uri("https://mykeyvault.vault.azure.net/"),
    new DefaultAzureCredential());
```

### 2.2 Authentication Methods

| Method | Use Case |
|--------|----------|
| **Managed Identity** | Apps running in Azure (App Service, VMs, Functions) |
| **DefaultAzureCredential** | Development and production (tries multiple methods) |
| **ClientSecretCredential** | Service principal with client secret |
| **ClientCertificateCredential** | Service principal with certificate |
| **InteractiveBrowserCredential** | Interactive user login (development) |

> **Exam Tip:** The recommended approach is always **managed identity** for Azure-hosted apps and **DefaultAzureCredential** for code that needs to work both locally and in Azure.

### 2.3 Key Vault References in App Service / Azure Functions

Instead of storing Key Vault secrets directly in App Settings, you can use Key Vault references:

**Format:**
```
@Microsoft.KeyVault(SecretUri=https://myvault.vault.azure.net/secrets/mysecret/)
@Microsoft.KeyVault(VaultName=myvault;SecretName=mysecret;SecretVersion=abc123)
```

**Requirements:**
- App Service/Function must have a **system-assigned or user-assigned managed identity**
- The identity must have **Get** permission on secrets in the Key Vault
- Works with vault access policies or Azure RBAC (Key Vault Secrets User role)
- The app reads the resolved value as a normal app setting -- no code changes needed

> **Exam Tip:** Key Vault references require only the **Get** permission for secrets, not List. The reference resolves automatically -- the application code just reads the setting like any other app setting.

---

## 3. Managed Identities

### 3.1 Overview

Managed identities eliminate the need for developers to manage credentials. Azure automatically manages the identity and its credentials.

**How it works:**
1. Azure creates an identity in Microsoft Entra ID (Azure AD) tied to the resource
2. Azure provisions credentials on the resource (rotated automatically)
3. Your code uses the Azure Instance Metadata Service (IMDS) endpoint to request tokens
4. The IMDS endpoint is `http://169.254.169.254/metadata/identity/oauth2/token` (not accessible from outside the VM/service)
5. For App Service, the endpoint is an environment variable: `IDENTITY_ENDPOINT`

### 3.2 System-Assigned vs User-Assigned

| Feature | System-Assigned | User-Assigned |
|---------|----------------|---------------|
| Creation | Created as part of the Azure resource | Created as a standalone Azure resource |
| Lifecycle | Tied to the resource; deleted when resource is deleted | Independent; must be explicitly deleted |
| Sharing | Cannot be shared across resources | Can be shared across multiple resources |
| Use case | Single resource, simple scenarios | Multiple resources needing same identity |
| Resource limit | One per resource | Multiple can be assigned to one resource |
| ARM template | `"identity": { "type": "SystemAssigned" }` | `"identity": { "type": "UserAssigned", "userAssignedIdentities": { "[resourceId]": {} } }` |

### 3.3 When to Use Which

**System-Assigned:**
- Workload contained within a single Azure resource
- Need identity lifecycle tied to the resource
- Simpler management for standalone resources

**User-Assigned:**
- Workload runs on multiple resources and can share a single identity
- Pre-authorization to a resource is needed (before resource is created)
- Resources are recycled frequently but permissions should stay consistent
- Example: Multiple VMs all needing access to the same Storage account

### 3.4 DefaultAzureCredential Resolution

In Azure-hosted environments, `DefaultAzureCredential` automatically uses the managed identity. In local development, it falls back to:
1. Environment variables
2. Workload Identity (Kubernetes)
3. Managed Identity
4. Azure CLI (`az login`)
5. Azure PowerShell (`Connect-AzAccount`)
6. Azure Developer CLI (`azd auth login`)
7. Interactive browser (if enabled)

### 3.5 Supported Azure Services

Managed identities are supported by many Azure services as both **source** (services that support having a managed identity) and **target** (services that support authentication via Entra ID tokens):

**Source services** (can have managed identity):
- App Service / Azure Functions
- Virtual Machines / VMSS
- Azure Kubernetes Service (AKS)
- Azure Container Instances
- Azure Logic Apps
- Azure Data Factory
- Azure API Management
- Azure Spring Apps

**Target services** (accept Entra ID tokens):
- Azure Key Vault
- Azure Storage (Blob, Queue, Table)
- Azure SQL Database
- Azure Service Bus
- Azure Event Hubs
- Azure Cosmos DB
- Azure Resource Manager

### 3.6 Assigning Permissions

After creating a managed identity, you must grant it access to target resources:

```bash
# Grant Key Vault access via RBAC
az role assignment create \
    --role "Key Vault Secrets User" \
    --assignee <managed-identity-principal-id> \
    --scope /subscriptions/<sub>/resourceGroups/<rg>/providers/Microsoft.KeyVault/vaults/<vault>
```

Or via vault access policy:
```bash
az keyvault set-policy \
    --name <vault-name> \
    --object-id <managed-identity-principal-id> \
    --secret-permissions get list
```

---

## 4. Azure App Configuration

### 4.1 Overview

Azure App Configuration is a managed service for centralizing application settings and feature flags. It complements Azure Key Vault (which stores secrets) and App Service settings (which are per-app).

**Key benefits:**
- Centralized configuration management
- Dynamic configuration updates without redeployment
- Feature flag management
- Integration with Key Vault for secret references
- Label-based configuration for multiple environments

### 4.2 Key-Value Pairs

- Fundamental data model: **key-value pairs**
- Keys are case-sensitive and can use any Unicode character
- Keys are commonly organized with a delimiter: `AppName:Service:Setting` or `AppName/Service/Setting`
- Values are Unicode strings
- Each key-value pair has an **optional label** for versioning/environment separation

### 4.3 Labels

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

### 4.4 Feature Flags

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

### 4.5 Configuration Refresh and Sentinel Keys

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

### 4.6 Key Vault References in App Configuration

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

---

## 5. App Configuration vs App Service Settings vs Key Vault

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

---

## 6. Best Practices

### Principle of Least Privilege
- Grant only the minimum permissions needed
- Use **Key Vault Secrets User** (read-only) for applications that only read secrets
- Use **Key Vault Secrets Officer** only for applications that need to create/update secrets
- Prefer Azure RBAC over vault access policies for granular control

### Secret Rotation
- Enable automatic key rotation policies in Key Vault
- Use Event Grid notifications for keys nearing expiration
- Implement rotation logic in Azure Functions triggered by Event Grid
- Never hard-code secrets or connection strings in application code

### Certificate Management
- Use Key Vault for certificate lifecycle management
- Enable auto-renewal for certificates from integrated CAs
- Monitor certificate expiration with Event Grid alerts
- Store certificates in Key Vault rather than in code or file system

### Network Security
- Use private endpoints for Key Vault in production
- Enable firewall rules to restrict Key Vault access
- Enable trusted Microsoft services bypass when using firewall
- Use service endpoints as a minimum network restriction

### Monitoring and Auditing
- Enable Key Vault logging via Azure Monitor (diagnostic settings)
- All Key Vault operations are logged
- Set up alerts for unauthorized access attempts
- Use Azure Policy to enforce Key Vault configuration standards (e.g., require purge protection)

---

## 7. Key Azure CLI Commands

```bash
# Key Vault
az keyvault create --name <vault> --resource-group <rg> --location <loc> --sku standard
az keyvault secret set --vault-name <vault> --name <secret> --value <value>
az keyvault secret show --vault-name <vault> --name <secret>
az keyvault key create --vault-name <vault> --name <key> --kty RSA --size 2048
az keyvault certificate create --vault-name <vault> --name <cert> --policy @policy.json

# Managed Identity
az webapp identity assign --resource-group <rg> --name <app>          # system-assigned
az identity create --resource-group <rg> --name <identity>             # user-assigned
az webapp identity assign --resource-group <rg> --name <app> \
    --identities <identity-resource-id>                                 # assign user-assigned

# App Configuration
az appconfig create --name <config> --resource-group <rg> --location <loc>
az appconfig kv set --name <config> --key <key> --value <value>
az appconfig kv set --name <config> --key <key> --value <value> --label <label>
az appconfig feature set --name <config> --feature <flag>
az appconfig feature enable --name <config> --feature <flag>
```

---

## 8. Secret Caching Strategies

Retrieving secrets from Key Vault on every request adds latency and can hit throttling limits (Key Vault enforces rate limits per vault). Implement caching to reduce calls.

### Key Vault Throttling Limits

| Operation | Limit (per 10 seconds) |
|-----------|----------------------|
| GET secrets/keys | 2,000 transactions |
| PUT/PATCH/DELETE | 500 transactions |

When throttled, Key Vault returns HTTP 429 (Too Many Requests) with a `Retry-After` header.

### Cache Locally, Refresh Periodically

The recommended pattern is to cache secret values in memory and refresh them on a schedule:

```csharp
public class CachedSecretProvider
{
    private readonly SecretClient _secretClient;
    private readonly IMemoryCache _cache;
    private readonly TimeSpan _cacheExpiration = TimeSpan.FromMinutes(15);

    public CachedSecretProvider(SecretClient secretClient, IMemoryCache cache)
    {
        _secretClient = secretClient;
        _cache = cache;
    }

    public async Task<string> GetSecretAsync(string secretName)
    {
        return await _cache.GetOrCreateAsync(
            $"kv-secret-{secretName}",
            async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = _cacheExpiration;
                var secret = await _secretClient.GetSecretAsync(secretName);
                return secret.Value.Value;
            }) ?? throw new InvalidOperationException($"Secret '{secretName}' not found");
    }
}
```

### Registration in DI

```csharp
// In Program.cs
builder.Services.AddMemoryCache();
builder.Services.AddSingleton(new SecretClient(
    new Uri("https://myvault.vault.azure.net/"),
    new DefaultAzureCredential()));
builder.Services.AddSingleton<CachedSecretProvider>();
```

### Caching Best Practices

| Practice | Rationale |
|----------|-----------|
| Cache for 5-15 minutes | Balances freshness with performance |
| Use `IMemoryCache` for single-instance apps | Simple, built-in, no external dependency |
| Use `IDistributedCache` for multi-instance apps | Shared cache across scaled-out instances |
| Handle `RequestFailedException` with retry | Key Vault may throttle under load |
| Never cache secrets in logs or telemetry | Secrets in logs are a security vulnerability |
| Invalidate cache on `SecretNewVersionCreated` event | Ensures cache reflects rotated secrets promptly |

### Event-Driven Cache Invalidation

For immediate uptake of rotated secrets, subscribe to `SecretNewVersionCreated` events and invalidate the cache entry:

```csharp
[Function("InvalidateSecretCache")]
public void Run(
    [EventGridTrigger] EventGridEvent eventGridEvent)
{
    var secretName = eventGridEvent.Subject;
    _cache.Remove($"kv-secret-{secretName}");
    _logger.LogInformation("Cache invalidated for secret: {SecretName}", secretName);
}
```

> **AI-200 Exam Tip:** Know the caching pattern -- cache secrets locally with `IMemoryCache`, set a reasonable TTL (5-15 minutes), and use Event Grid events to invalidate the cache when secrets rotate.
