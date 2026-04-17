# AI-200 Migration — Chunk 5: Key Vault Expansion (split from chunk5-polish)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Expand Key Vault content with AI-200-specific topics, review practice questions for exam relevance, and cross-reference content for consistency.

**Architecture:** Targeted additions to Key Vault topic, then a polish sweep across its supporting files. No new topics created.

**Tech Stack:** Markdown, C#, Azure CLI

**Dependencies:** Chunks 1-4 must be completed first — all content must be in place before the polish pass.

---

## Task 1: Key Vault Expansion — notes.md

**File:** `06-secrets-and-configuration/01-key-vault/notes.md`

- [ ] **Step 1.1:** Read the existing `06-secrets-and-configuration/01-key-vault/notes.md` to understand current content and find the insertion point.

- [ ] **Step 1.2:** Insert the following content at the end of the file, before any `---` footer or final section. If the file already has a "Key Rotation" section from the migration, expand it. If not, add after the last substantive section.

**Content to add:**

---

## Secret Rotation

### Automatic Rotation Policies

Azure Key Vault supports automatic rotation for secrets and keys through rotation policies. A rotation policy defines when and how a secret or key is rotated.

**Rotation policy components:**
- **Rotation interval** -- how frequently the secret is rotated (e.g., every 90 days)
- **Notification interval** -- how far before expiry to fire a Near Expiry event (default: 30 days)
- **Expiry time** -- how long the secret is valid after rotation

**Supported automatic rotation:**
- Storage account keys (built-in, fully automatic)
- Custom rotation via Event Grid + Azure Functions (for any secret type)

```bash
# Set a rotation policy on a key
az keyvault key rotation-policy update \
    --vault-name <vault> \
    --name <key-name> \
    --value @rotation-policy.json

# Example rotation-policy.json
# {
#   "lifetimeActions": [
#     {
#       "trigger": { "timeAfterCreate": "P90D" },
#       "action": { "type": "Rotate" }
#     },
#     {
#       "trigger": { "timeBeforeExpiry": "P30D" },
#       "action": { "type": "Notify" }
#     }
#   ],
#   "attributes": {
#     "expiryTime": "P120D"
#   }
# }
```

### Event Grid Integration for Rotation

Key Vault publishes events to Azure Event Grid for lifecycle changes. Use these events to trigger custom rotation logic.

**Key events:**
| Event | When It Fires |
|-------|---------------|
| `Microsoft.KeyVault.SecretNearExpiry` | Secret is within 30 days of expiry (configurable) |
| `Microsoft.KeyVault.SecretExpired` | Secret has expired |
| `Microsoft.KeyVault.KeyNearExpiry` | Key is within 30 days of expiry |
| `Microsoft.KeyVault.KeyExpired` | Key has expired |
| `Microsoft.KeyVault.CertificateNearExpiry` | Certificate is within 30 days of expiry |
| `Microsoft.KeyVault.CertificateExpired` | Certificate has expired |
| `Microsoft.KeyVault.SecretNewVersionCreated` | New secret version created (after rotation) |
| `Microsoft.KeyVault.KeyNewVersionCreated` | New key version created |

**Custom rotation pattern:**
1. Key Vault fires `SecretNearExpiry` event to Event Grid
2. Event Grid triggers an Azure Function
3. Azure Function generates a new secret value (e.g., regenerates a database password)
4. Azure Function updates the target service with the new credential
5. Azure Function stores the new secret value in Key Vault (creates a new version)
6. Key Vault fires `SecretNewVersionCreated` confirming the rotation

```csharp
// Azure Function triggered by Event Grid for secret rotation
[Function("RotateSecret")]
public async Task Run(
    [EventGridTrigger] EventGridEvent eventGridEvent)
{
    var secretName = eventGridEvent.Subject;
    _logger.LogInformation("Rotating secret: {SecretName}", secretName);

    // 1. Generate new credential on the target service
    var newPassword = await _targetService.RegenerateCredentialAsync();

    // 2. Store the new value in Key Vault
    var secretClient = new SecretClient(
        new Uri("https://myvault.vault.azure.net/"),
        new DefaultAzureCredential());

    await secretClient.SetSecretAsync(secretName, newPassword);

    _logger.LogInformation("Secret {SecretName} rotated successfully", secretName);
}
```

> **AI-200 Exam Tip:** Secret rotation with Event Grid is a common scenario. Remember the pattern: Key Vault event -> Event Grid -> Azure Function -> update target service -> update Key Vault.

### Certificate Rotation

Certificates managed by Key Vault can be rotated automatically when integrated with a supported Certificate Authority (CA):

- **Integrated CAs:** DigiCert and GlobalSign support fully automatic renewal
- **Non-integrated CAs:** Key Vault fires `CertificateNearExpiry` events; you handle renewal manually or via automation
- **Self-signed certificates:** Key Vault can auto-renew self-signed certificates based on the certificate policy

**Certificate lifecycle actions:**
```bash
# Create a certificate with auto-renewal (self-signed)
az keyvault certificate create \
    --vault-name <vault> \
    --name <cert-name> \
    --policy @cert-policy.json

# cert-policy.json includes:
# "lifetime_actions": [
#   {
#     "trigger": { "days_before_expiry": 30 },
#     "action": { "action_type": "AutoRenew" }
#   }
# ]
```

### Key Rotation Policies

Key rotation policies automate the creation of new key versions:

```bash
# View the current rotation policy for a key
az keyvault key rotation-policy show \
    --vault-name <vault> \
    --name <key-name>

# Rotate a key immediately (on-demand)
az keyvault key rotate \
    --vault-name <vault> \
    --name <key-name>
```

After rotation, applications using the key should reference the key without a version (e.g., `https://vault.vault.azure.net/keys/mykey`) so they automatically use the latest version. Pinning to a specific version prevents automatic uptake of rotated keys.

---

## Secret Caching Strategies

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

> **AI-200 Exam Tip:** Know the caching pattern — cache secrets locally with `IMemoryCache`, set a reasonable TTL (5-15 minutes), and use Event Grid events to invalidate the cache when secrets rotate.

---

## Task 2: Key Vault Expansion — cheat-sheet.md

**File:** `06-secrets-and-configuration/01-key-vault/cheat-sheet.md`

- [ ] **Step 2.1:** Read the existing `06-secrets-and-configuration/01-key-vault/cheat-sheet.md`.

- [ ] **Step 2.2:** Insert the following content before the "Exam Gotchas" section (or at the end if no such section exists).

**Content to add:**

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

## Task 3: Key Vault Expansion — practice-questions.md

**File:** `06-secrets-and-configuration/01-key-vault/practice-questions.md`

- [ ] **Step 3.1:** Read the existing `06-secrets-and-configuration/01-key-vault/practice-questions.md` to determine the current question count and numbering.

- [ ] **Step 3.2:** Append the following 4 new questions at the end of the file (adjust question numbers to continue from the last existing question).

**Content to add:**

---

## Question N+1

Your application retrieves a secret from Azure Key Vault on every incoming HTTP request. During a load test with 500 concurrent requests, your application starts receiving HTTP 429 responses from Key Vault. What should you do to resolve this issue?

A. Upgrade the Key Vault to the Premium tier
B. Cache the secret value using `IMemoryCache` with a time-based expiration and refresh periodically
C. Create multiple Key Vaults and distribute requests across them
D. Increase the Key Vault throughput capacity in the Azure portal

<details>
<summary>Answer</summary>

**B. Cache the secret value using `IMemoryCache` with a time-based expiration and refresh periodically**

Key Vault enforces rate limits (2,000 GET transactions per 10 seconds per vault). The correct solution is to cache secret values locally and refresh them periodically (e.g., every 5-15 minutes). HTTP 429 indicates throttling. There is no "throughput capacity" setting to increase (D). While distributing across vaults (C) would technically work, it adds unnecessary complexity. The Premium tier (A) does not change rate limits.

</details>

---

## Question N+2

You need to implement automatic secret rotation for a database connection string stored in Azure Key Vault. When the secret is within 30 days of expiry, a new password should be generated and stored in Key Vault. Which combination of services should you use?

A. Azure Key Vault rotation policy + Azure Automation runbook
B. Azure Key Vault Near Expiry event + Azure Event Grid + Azure Function
C. Azure Key Vault + Azure Policy + Azure Monitor alert
D. Azure Key Vault + Azure Logic App scheduled trigger

<details>
<summary>Answer</summary>

**B. Azure Key Vault Near Expiry event + Azure Event Grid + Azure Function**

The standard rotation pattern is: Key Vault fires a `SecretNearExpiry` event to Event Grid, which triggers an Azure Function. The Function generates a new database password, updates the database, and stores the new password in Key Vault. Azure Automation (A) could work but is not the recommended pattern. Azure Policy (C) is for governance, not rotation. A scheduled Logic App (D) does not react to the near-expiry event and would run regardless of whether rotation is needed.

</details>

---

## Question N+3

You configure a key rotation policy on an Azure Key Vault key with a rotation interval of 90 days. Your application references the key using the URI `https://myvault.vault.azure.net/keys/mykey/abc123def456`. After the key rotates, the application stops working. What is the cause?

A. The key rotation policy deleted the old key version
B. The application is pinned to a specific key version and does not automatically use the new version
C. The key rotation changed the key type from RSA to EC
D. The application's managed identity lost access after rotation

<details>
<summary>Answer</summary>

**B. The application is pinned to a specific key version and does not automatically use the new version**

The URI includes a specific version identifier (`abc123def456`). When Key Vault rotates the key, it creates a new version, but the application continues to reference the old version. To automatically use the latest version, reference the key without a version: `https://myvault.vault.azure.net/keys/mykey`. Key rotation creates a new version but does not delete old versions (A). Rotation does not change the key type (C) or affect RBAC assignments (D).

</details>

---

## Question N+4

Your application caches Key Vault secrets using `IMemoryCache` with a 15-minute expiration. A security incident requires an immediate secret rotation. After rotating the secret in Key Vault, you need the application to pick up the new value within seconds, not minutes. What should you implement?

A. Reduce the cache expiration to 5 seconds
B. Subscribe to the `SecretNewVersionCreated` Event Grid event and invalidate the cache entry
C. Restart the application after every secret rotation
D. Disable caching entirely and read from Key Vault on every request

<details>
<summary>Answer</summary>

**B. Subscribe to the `SecretNewVersionCreated` Event Grid event and invalidate the cache entry**

The event-driven cache invalidation pattern provides near-instant cache refresh when secrets change, without sacrificing the performance benefits of caching during normal operation. Reducing cache TTL to 5 seconds (A) defeats the purpose of caching and would increase Key Vault calls significantly. Restarting the application (C) causes downtime. Disabling caching (D) risks throttling under load.

</details>

---

## Task 4: Key Vault Expansion — hands-on-lab.md

**File:** `06-secrets-and-configuration/01-key-vault/hands-on-lab.md`

- [ ] **Step 4.1:** Read the existing `06-secrets-and-configuration/01-key-vault/hands-on-lab.md`.

- [ ] **Step 4.2:** Append the following lab exercise at the end of the file (before any Cleanup section — if there is an existing Cleanup, insert this lab before it and update the Cleanup to include these resources).

**Content to add:**

---

## Lab: Configure Secret Rotation with Event Grid

### Objective

Configure a Key Vault secret with an expiry, create an Event Grid subscription for near-expiry events, and implement an Azure Function that rotates the secret.

### Step 1: Create Resources

```bash
RESOURCE_GROUP="rg-ai200-rotation-lab"
LOCATION="eastus"
KEYVAULT_NAME="kv-rotation-$(openssl rand -hex 4)"
FUNC_APP_NAME="func-rotation-$(openssl rand -hex 4)"
STORAGE_ACCOUNT="strotation$(openssl rand -hex 4)"

# Create resource group
az group create --name $RESOURCE_GROUP --location $LOCATION

# Create Key Vault with RBAC
az keyvault create \
    --name $KEYVAULT_NAME \
    --resource-group $RESOURCE_GROUP \
    --location $LOCATION \
    --enable-rbac-authorization true

# Assign yourself Key Vault Administrator
USER_OBJECT_ID=$(az ad signed-in-user show --query id -o tsv)
KV_ID=$(az keyvault show --name $KEYVAULT_NAME --query id -o tsv)

az role assignment create \
    --role "Key Vault Administrator" \
    --assignee $USER_OBJECT_ID \
    --scope $KV_ID

sleep 30

# Create a secret with a short expiry (for testing)
EXPIRY_DATE=$(date -u -d "+2 hours" +%Y-%m-%dT%H:%M:%SZ 2>/dev/null || date -u -v+2H +%Y-%m-%dT%H:%M:%SZ)

az keyvault secret set \
    --vault-name $KEYVAULT_NAME \
    --name "DatabasePassword" \
    --value "OriginalPassword123!" \
    --expires "$EXPIRY_DATE"

echo "Key Vault: $KEYVAULT_NAME"
```

### Step 2: Create the Rotation Function

```bash
# Create storage account for Function App
az storage account create \
    --name $STORAGE_ACCOUNT \
    --resource-group $RESOURCE_GROUP \
    --location $LOCATION \
    --sku Standard_LRS

# Create Function App
az functionapp create \
    --name $FUNC_APP_NAME \
    --resource-group $RESOURCE_GROUP \
    --storage-account $STORAGE_ACCOUNT \
    --consumption-plan-location $LOCATION \
    --runtime dotnet-isolated \
    --functions-version 4

# Enable system-assigned managed identity
az functionapp identity assign \
    --name $FUNC_APP_NAME \
    --resource-group $RESOURCE_GROUP

FUNC_PRINCIPAL_ID=$(az functionapp identity show \
    --name $FUNC_APP_NAME \
    --resource-group $RESOURCE_GROUP \
    --query principalId -o tsv)

# Grant the Function App access to Key Vault secrets
az role assignment create \
    --role "Key Vault Secrets Officer" \
    --assignee $FUNC_PRINCIPAL_ID \
    --scope $KV_ID

# Set Key Vault URI as app setting
az functionapp config appsettings set \
    --name $FUNC_APP_NAME \
    --resource-group $RESOURCE_GROUP \
    --settings "KeyVaultUri=https://$KEYVAULT_NAME.vault.azure.net/"
```

### Step 3: Write the Function Code

Create a new .NET isolated Function project locally:

```bash
mkdir rotation-function && cd rotation-function
func init --worker-runtime dotnet-isolated --target-framework net8.0
func new --name RotateSecret --template "EventGridTrigger"
dotnet add package Azure.Security.KeyVault.Secrets
dotnet add package Azure.Identity
```

Replace `RotateSecret.cs`:

```csharp
using Azure.Identity;
using Azure.Messaging.EventGrid;
using Azure.Security.KeyVault.Secrets;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace RotationFunction;

public class RotateSecret
{
    private readonly ILogger<RotateSecret> _logger;

    public RotateSecret(ILogger<RotateSecret> logger)
    {
        _logger = logger;
    }

    [Function(nameof(RotateSecret))]
    public async Task Run(
        [EventGridTrigger] EventGridEvent eventGridEvent)
    {
        _logger.LogInformation("Event type: {Type}, Subject: {Subject}",
            eventGridEvent.EventType, eventGridEvent.Subject);

        // Extract secret name from the subject
        // Subject format: /secrets/DatabasePassword
        var secretName = eventGridEvent.Subject.Split('/').Last();

        var vaultUri = Environment.GetEnvironmentVariable("KeyVaultUri")
            ?? throw new InvalidOperationException("KeyVaultUri not configured");

        var client = new SecretClient(new Uri(vaultUri), new DefaultAzureCredential());

        // Generate a new secret value (in production, this would update the target service)
        var newPassword = $"Rotated-{Guid.NewGuid():N}";

        // Store the new secret version in Key Vault
        await client.SetSecretAsync(secretName, newPassword);

        _logger.LogInformation("Secret '{SecretName}' rotated successfully", secretName);
    }
}
```

### Step 4: Deploy and Subscribe to Events

```bash
# Deploy the function
func azure functionapp publish $FUNC_APP_NAME

# Get the function endpoint
FUNC_ENDPOINT=$(az functionapp function show \
    --name $FUNC_APP_NAME \
    --resource-group $RESOURCE_GROUP \
    --function-name RotateSecret \
    --query invokeUrlTemplate -o tsv)

# Create Event Grid subscription for near-expiry events
az eventgrid event-subscription create \
    --name secret-rotation-sub \
    --source-resource-id $KV_ID \
    --endpoint "$FUNC_ENDPOINT" \
    --endpoint-type azurefunction \
    --included-event-types \
        Microsoft.KeyVault.SecretNearExpiry \
        Microsoft.KeyVault.SecretExpired
```

### Step 5: Verify

```bash
# Check current secret value
az keyvault secret show --vault-name $KEYVAULT_NAME --name DatabasePassword --query value -o tsv

# List secret versions (should show original version)
az keyvault secret list-versions --vault-name $KEYVAULT_NAME --name DatabasePassword \
    --query "[].{version:id, created:attributes.created}" -o table

# After the near-expiry event fires (or for testing, manually invoke the function),
# check for a new version:
az keyvault secret list-versions --vault-name $KEYVAULT_NAME --name DatabasePassword \
    --query "[].{version:id, created:attributes.created}" -o table
```

### Key Takeaways

1. Key Vault publishes lifecycle events (near-expiry, expired, new version) to Event Grid
2. Azure Functions can subscribe to these events to implement custom rotation logic
3. The rotation function needs **Key Vault Secrets Officer** role (not just User) because it writes new secret versions
4. Applications should reference secrets without a version to automatically pick up rotated values
5. Combine rotation with cache invalidation for immediate uptake of new secrets
