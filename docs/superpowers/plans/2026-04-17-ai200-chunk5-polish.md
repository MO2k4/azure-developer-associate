# AI-200 Migration — Chunk 5: Polish

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Expand Key Vault and App Configuration content with AI-200-specific topics, review all practice questions for exam relevance, and cross-reference all content for consistency.

**Architecture:** Targeted additions to two existing topics, then a sweep across all 7 learning paths for consistency and relevance. No new topics created.

**Tech Stack:** Markdown, C#, Azure CLI

**Dependencies:** Chunks 1-4 must be completed first — all content must be in place before the polish pass.

---

## Task 1: Key Vault Expansion — notes.md

**File:** `06-secrets-and-configuration/01-key-vault/notes.md`

- [ ] **Step 1.1:** Read the existing `06-secrets-and-configuration/01-key-vault/notes.md` to understand current content and find the insertion point.

- [ ] **Step 1.2:** Insert the following content at the end of the file, before any `---` footer or final section. If the file already has a "Key Rotation" section from the migration, expand it. If not, add after the last substantive section.

**Content to add:**

```markdown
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
```

---

## Task 2: Key Vault Expansion — cheat-sheet.md

**File:** `06-secrets-and-configuration/01-key-vault/cheat-sheet.md`

- [ ] **Step 2.1:** Read the existing `06-secrets-and-configuration/01-key-vault/cheat-sheet.md`.

- [ ] **Step 2.2:** Insert the following content before the "Exam Gotchas" section (or at the end if no such section exists).

**Content to add:**

```markdown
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
```

---

## Task 3: Key Vault Expansion — practice-questions.md

**File:** `06-secrets-and-configuration/01-key-vault/practice-questions.md`

- [ ] **Step 3.1:** Read the existing `06-secrets-and-configuration/01-key-vault/practice-questions.md` to determine the current question count and numbering.

- [ ] **Step 3.2:** Append the following 4 new questions at the end of the file (adjust question numbers to continue from the last existing question).

**Content to add:**

```markdown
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
```

---

## Task 4: Key Vault Expansion — hands-on-lab.md

**File:** `06-secrets-and-configuration/01-key-vault/hands-on-lab.md`

- [ ] **Step 4.1:** Read the existing `06-secrets-and-configuration/01-key-vault/hands-on-lab.md`.

- [ ] **Step 4.2:** Append the following lab exercise at the end of the file (before any Cleanup section — if there is an existing Cleanup, insert this lab before it and update the Cleanup to include these resources).

**Content to add:**

```markdown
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
```

---

## Task 5: App Configuration Expansion — notes.md

**File:** `06-secrets-and-configuration/02-app-configuration/notes.md`

- [ ] **Step 5.1:** Read the existing `06-secrets-and-configuration/02-app-configuration/notes.md` to understand current content and find insertion points.

- [ ] **Step 5.2:** Insert the following content at the end of the file (or expand existing sections if they are thin). If there are already thin Feature Flags or Labels sections from migration, replace them with this expanded content.

**Content to add:**

```markdown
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
```

---

## Task 6: App Configuration Expansion — cheat-sheet.md

**File:** `06-secrets-and-configuration/02-app-configuration/cheat-sheet.md`

- [ ] **Step 6.1:** Read the existing `06-secrets-and-configuration/02-app-configuration/cheat-sheet.md`.

- [ ] **Step 6.2:** Insert the following content before the "Exam Gotchas" section (or at the end).

**Content to add:**

```markdown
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
```

---

## Task 7: App Configuration Expansion — practice-questions.md

**File:** `06-secrets-and-configuration/02-app-configuration/practice-questions.md`

- [ ] **Step 7.1:** Read the existing `06-secrets-and-configuration/02-app-configuration/practice-questions.md`.

- [ ] **Step 7.2:** Append the following 4 new questions (adjust numbering).

**Content to add:**

```markdown
---

## Question N+1

You are implementing feature flags in an ASP.NET Core application using Azure App Configuration. You want the "NewDashboard" feature to be enabled for all users in the "InternalTesters" group, 20% of users in the "ExternalBeta" group, and 5% of all other users. Which feature filter and configuration should you use?

A. Percentage filter with Value = 5
B. TimeWindow filter with Start set to the current date
C. Targeting filter with Users, Groups with RolloutPercentage, and DefaultRolloutPercentage
D. Two separate feature flags with different percentage filters

<details>
<summary>Answer</summary>

**C. Targeting filter with Users, Groups with RolloutPercentage, and DefaultRolloutPercentage**

The Targeting filter supports the exact scenario described: specific groups with different rollout percentages and a default percentage for everyone else. Configure it with `Groups: [{"Name": "InternalTesters", "RolloutPercentage": 100}, {"Name": "ExternalBeta", "RolloutPercentage": 20}]` and `DefaultRolloutPercentage: 5`. The percentage filter (A) cannot differentiate between groups. TimeWindow (B) is time-based, not user-based.

</details>

---

## Question N+2

Your application loads Azure App Configuration values using the following code:

```csharp
options.Select(KeyFilter.Any, LabelFilter.Null)
       .Select(KeyFilter.Any, "Staging");
```

The configuration store has these values:

| Key | Label | Value |
|-----|-------|-------|
| App:Theme | (null) | light |
| App:Theme | Staging | dark |
| App:MaxItems | (null) | 50 |

What are the values of `App:Theme` and `App:MaxItems` in the application?

A. App:Theme = "light", App:MaxItems = "50"
B. App:Theme = "dark", App:MaxItems = "50"
C. App:Theme = "dark", App:MaxItems = null
D. App:Theme = "light", App:MaxItems = null

<details>
<summary>Answer</summary>

**B. App:Theme = "dark", App:MaxItems = "50"**

The second `.Select()` call overrides values from the first for matching keys. `App:Theme` exists with both the null label ("light") and the "Staging" label ("dark"). The Staging value overrides the null value, so `App:Theme` = "dark". `App:MaxItems` only exists with the null label, so it retains the value "50" from the first `.Select()`.

</details>

---

## Question N+3

You need to ensure that your application's configuration can be rolled back to a known-good state if a deployment causes issues. Which Azure App Configuration feature should you use?

A. Labels with version numbers
B. Configuration snapshots
C. Soft delete with recovery
D. Key Vault references with secret versioning

<details>
<summary>Answer</summary>

**B. Configuration snapshots**

Configuration snapshots capture an immutable, point-in-time view of your configuration. If a deployment introduces bad configuration, you can load the previous snapshot to restore known-good values. Labels (A) could achieve a similar effect but require manual management. Soft delete (C) applies to deleted key-values, not to value changes. Key Vault references (D) only apply to secrets, not general configuration.

</details>

---

## Question N+4

You create a custom feature filter named "BrowserFilter" that checks the user agent string. The filter is registered in your application, but the feature flag in App Configuration references the filter name "Browser". The feature always evaluates to false. What is the likely cause?

A. Custom filters are not supported with Azure App Configuration
B. The filter class is missing the `[FilterAlias("Browser")]` attribute, so the filter name does not match
C. Custom filters require the Premium tier of App Configuration
D. The feature flag must be set to `enabled: false` for custom filters to work

<details>
<summary>Answer</summary>

**B. The filter class is missing the `[FilterAlias("Browser")]` attribute, so the filter name does not match**

The feature management library matches filter names from App Configuration to filter classes using the `[FilterAlias]` attribute. If the attribute is missing or does not match the name in App Configuration, the filter is not found and the feature evaluates to its default state (false when no matching filter). Custom filters work on all App Configuration tiers (A, C are wrong). Features must be `enabled: true` for filters to be evaluated (D is wrong).

</details>
```

---

## Task 8: App Configuration Expansion — hands-on-lab.md

**File:** `06-secrets-and-configuration/02-app-configuration/hands-on-lab.md`

- [ ] **Step 8.1:** Read the existing `06-secrets-and-configuration/02-app-configuration/hands-on-lab.md`.

- [ ] **Step 8.2:** Append the following lab exercise (before any Cleanup section).

**Content to add:**

```markdown
---

## Lab: Feature Flags with Targeting Filter

### Objective

Create feature flags with targeting filters in Azure App Configuration, implement the targeting context in an ASP.NET Core application, and observe different users seeing different features.

### Step 1: Create App Configuration and Feature Flags

```bash
RESOURCE_GROUP="rg-ai200-featureflags-lab"
LOCATION="eastus"
APPCONFIG_NAME="appconfig-ff-$(openssl rand -hex 4)"

az group create --name $RESOURCE_GROUP --location $LOCATION

az appconfig create \
    --name $APPCONFIG_NAME \
    --resource-group $RESOURCE_GROUP \
    --location $LOCATION \
    --sku Standard

# Create a simple on/off feature flag
az appconfig feature set --name $APPCONFIG_NAME --feature "DarkMode" --yes
az appconfig feature enable --name $APPCONFIG_NAME --feature "DarkMode" --yes

# Create a feature flag with targeting filter
az appconfig feature set --name $APPCONFIG_NAME --feature "NewDashboard" --yes
az appconfig feature enable --name $APPCONFIG_NAME --feature "NewDashboard" --yes
az appconfig feature filter add --name $APPCONFIG_NAME --feature "NewDashboard" \
    --filter-name "Microsoft.Targeting" \
    --filter-parameters \
        Audience='{"Users":["admin@contoso.com"],"Groups":[{"Name":"BetaTesters","RolloutPercentage":100}],"DefaultRolloutPercentage":0}'

# Create a feature flag with time window filter
az appconfig feature set --name $APPCONFIG_NAME --feature "HolidayBanner" --yes
az appconfig feature enable --name $APPCONFIG_NAME --feature "HolidayBanner" --yes
az appconfig feature filter add --name $APPCONFIG_NAME --feature "HolidayBanner" \
    --filter-name "Microsoft.TimeWindow" \
    --filter-parameters Start="2026-01-01T00:00:00Z" End="2099-12-31T23:59:59Z"

APPCONFIG_CONN=$(az appconfig credential list \
    --name $APPCONFIG_NAME \
    --resource-group $RESOURCE_GROUP \
    --query "[?name=='Primary Read Only'].connectionString" -o tsv)

echo "App Config: $APPCONFIG_NAME"
echo "Connection String: $APPCONFIG_CONN"
```

### Step 2: Create ASP.NET Core Application

```bash
mkdir featureflags-lab && cd featureflags-lab
dotnet new web
dotnet add package Microsoft.Azure.AppConfiguration.AspNetCore
dotnet add package Microsoft.FeatureManagement.AspNetCore
```

Replace `Program.cs`:

```csharp
using Microsoft.FeatureManagement;
using Microsoft.FeatureManagement.FeatureFilters;

var builder = WebApplication.CreateBuilder(args);

string connectionString = Environment.GetEnvironmentVariable("APPCONFIG_CONNECTION_STRING")
    ?? throw new InvalidOperationException("APPCONFIG_CONNECTION_STRING not set.");

builder.Configuration.AddAzureAppConfiguration(options =>
{
    options.Connect(connectionString)
           .UseFeatureFlags(ff =>
           {
               ff.CacheExpirationInterval = TimeSpan.FromSeconds(10);
           });
});

builder.Services.AddAzureAppConfiguration();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<ITargetingContextAccessor, SimpleTargetingContextAccessor>();
builder.Services.AddFeatureManagement()
    .WithTargeting();

var app = builder.Build();

app.UseAzureAppConfiguration();

// Simulate different users via query string: ?user=alice&group=BetaTesters
app.MapGet("/", async (IFeatureManager featureManager, HttpContext context) =>
{
    var user = context.Request.Query["user"].FirstOrDefault() ?? "anonymous";
    var group = context.Request.Query["group"].FirstOrDefault() ?? "None";

    var darkMode = await featureManager.IsEnabledAsync("DarkMode");
    var newDashboard = await featureManager.IsEnabledAsync("NewDashboard");
    var holidayBanner = await featureManager.IsEnabledAsync("HolidayBanner");

    return Results.Ok(new
    {
        User = user,
        Group = group,
        Features = new
        {
            DarkMode = darkMode,
            NewDashboard = newDashboard,
            HolidayBanner = holidayBanner
        }
    });
});

app.Run();

// Simple targeting context that reads user/group from query string
public class SimpleTargetingContextAccessor : ITargetingContextAccessor
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public SimpleTargetingContextAccessor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public ValueTask<TargetingContext> GetContextAsync()
    {
        var context = _httpContextAccessor.HttpContext;
        var userId = context?.Request.Query["user"].FirstOrDefault() ?? "anonymous";
        var group = context?.Request.Query["group"].FirstOrDefault();

        return new ValueTask<TargetingContext>(new TargetingContext
        {
            UserId = userId,
            Groups = group != null ? new[] { group } : Array.Empty<string>()
        });
    }
}
```

### Step 3: Test

```bash
export APPCONFIG_CONNECTION_STRING="<your-connection-string>"
dotnet run
```

In another terminal:

```bash
# Anonymous user -- should see DarkMode and HolidayBanner, but NOT NewDashboard
curl "http://localhost:5000/?user=anonymous"

# Admin user -- should see all features including NewDashboard
curl "http://localhost:5000/?user=admin@contoso.com"

# Beta tester -- should see NewDashboard via group targeting
curl "http://localhost:5000/?user=testuser&group=BetaTesters"

# Regular user -- should NOT see NewDashboard (DefaultRolloutPercentage is 0)
curl "http://localhost:5000/?user=regularuser"
```

### Expected Results

| User | DarkMode | NewDashboard | HolidayBanner |
|------|----------|--------------|---------------|
| anonymous | true | false | true |
| admin@contoso.com | true | true | true |
| testuser (BetaTesters) | true | true | true |
| regularuser | true | false | true |

### Key Takeaways

1. **Targeting filter** enables per-user and per-group feature rollout with percentage control
2. **`ITargetingContextAccessor`** provides user identity to the feature management library
3. **Targeting is sticky** -- the same user always gets the same result for a given percentage
4. **Multiple filters** on a single feature flag are evaluated with OR logic
5. **`UseAzureAppConfiguration()` middleware** is required for feature flag cache refresh
```

---

## Task 9: Practice Question Review — AZ-204 Reference Sweep

Review every `practice-questions.md` file across all 7 learning paths. The goal: ensure questions reference AI-200 context, not AZ-204-specific concepts. Content that is topically relevant to AI-200 (even if it originated in AZ-204) should be kept but have exam references updated.

### Files to review after chunks 1-4:

The post-migration structure should contain practice-questions.md files at these paths:

```
01-container-hosting/01-container-registry/practice-questions.md
01-container-hosting/02-app-service-containers/practice-questions.md
01-container-hosting/03-container-apps/practice-questions.md
01-container-hosting/04-aks-deployment/practice-questions.md
01-container-hosting/05-aks-configuration/practice-questions.md
01-container-hosting/06-aks-monitoring/practice-questions.md
02-cosmos-db/01-cosmos-nosql-ai/practice-questions.md
03-postgresql-vector-search/01-postgresql-fundamentals/practice-questions.md
03-postgresql-vector-search/02-pgvector-embeddings/practice-questions.md
03-postgresql-vector-search/03-vector-search-optimization/practice-questions.md
04-azure-managed-redis/01-redis-data-operations/practice-questions.md
04-azure-managed-redis/02-redis-event-messaging/practice-questions.md
04-azure-managed-redis/03-redis-vector-storage/practice-questions.md
05-backend-services/01-service-bus/practice-questions.md
05-backend-services/02-event-grid/practice-questions.md
05-backend-services/03-azure-functions/practice-questions.md
06-secrets-and-configuration/01-key-vault/practice-questions.md
06-secrets-and-configuration/02-app-configuration/practice-questions.md
07-observability/01-opentelemetry/practice-questions.md
07-observability/02-logs-metrics-analysis/practice-questions.md
```

- [ ] **Step 9.1:** For each practice-questions.md file listed above, read the file and check for:
  1. Any literal reference to "AZ-204" in headers, questions, or explanations -- replace with "AI-200"
  2. Questions about **Blob Storage** concepts (access tiers, lifecycle policies, SAS tokens for blobs, redundancy options, static website hosting, immutable storage) -- these are NOT on AI-200. Remove or rewrite to AI-200-relevant context.
  3. Questions about **API Management** (policies, subscription keys, APIM tiers, caching policies, CORS, self-hosted gateway) -- these are NOT on AI-200. Remove any that leaked through.
  4. Questions about **Event Hubs** (throughput units, partitions, capture, consumer groups, EventProcessorClient) -- these are NOT on AI-200. Remove any that leaked through.
  5. Questions about **Microsoft Graph** (batch requests, OData parameters, ConsistencyLevel header, Graph SDK) -- these are NOT on AI-200. Remove any that leaked through.
  6. Questions about **SAS tokens** (user delegation SAS, stored access policies, service SAS) -- these are NOT on AI-200. Remove any that leaked through.
  7. Verify that answer explanations do not say "on the AZ-204 exam" or similar phrases.

- [ ] **Step 9.2:** **Specific files most likely to have AZ-204-only content (from migration):**

  **`01-container-hosting/01-container-registry/practice-questions.md`** -- may contain ACI questions from old containerized solutions topic. The following ACI-specific questions (if present) should be REMOVED because ACI is not on AI-200:
  - Questions about ACI restart policies (`Always`, `Never`, `OnFailure`)
  - Questions about ACI volume types (`emptyDir`, `Azure Files`, `secret`, `gitRepo`)
  - Questions about ACI multi-container group OS restrictions (Linux only)
  - Questions about ACI deployment formats (YAML vs ARM template)
  - Questions about ACI persistent storage

  ACR and Container Apps questions should be KEPT.

  **`01-container-hosting/02-app-service-containers/practice-questions.md`** -- may contain App Service questions not related to container deployment. The following should be REMOVED or REWRITTEN:
  - Questions about non-container deployment methods (ZIP deploy, Run from Package) unless containerized
  - Questions about App Service diagnostic logging auto-disable behavior (12-hour Windows behavior)
  - Questions about Hybrid Connections
  - Questions about auto-swap (Windows-only feature)

  Keep: container deployment, deployment slots for containers, scaling, VNet integration.

  **`05-backend-services/02-event-grid/practice-questions.md`** -- may contain Event Hubs questions from old event-based-solutions topic. REMOVE all Event Hubs questions:
  - Questions about partition keys for ordering in Event Hubs
  - Questions about EventProcessorClient and checkpoint stores
  - Questions about Event Hubs Capture (Avro format)
  - Questions about throughput units
  - Questions about TryAdd() on EventDataBatch
  - Questions about Event Hubs consumer groups

  Keep: all Event Grid questions.

  **`06-secrets-and-configuration/01-key-vault/practice-questions.md`** -- may contain questions about SAS tokens or Microsoft Graph. REMOVE:
  - Questions about SAS token types (user delegation, service, account SAS)
  - Questions about stored access policies on blob containers
  - Questions about Microsoft Graph batch requests, OData parameters, or ConsistencyLevel header
  - Questions about Microsoft Graph SDK
  - Questions about OAuth flows (authorization code, implicit, client credentials, device code, on-behalf-of) -- these are auth topics not covered in AI-200 Key Vault context

  Keep: all Key Vault, managed identity, and App Configuration questions.

- [ ] **Step 9.3:** For any question removed, verify the total question count per file stays at a minimum of 10. If removing questions brings the count below 10, add replacement questions on AI-200-relevant topics for that file. New questions should follow the established style (scenario-based, 4 options A-D, detailed explanation in `<details>` block).

- [ ] **Step 9.4:** Do a global find-and-replace of "AZ-204" -> "AI-200" across all practice-questions.md files. Also update references in answer explanations that say "frequently tested on the AZ-204 exam" to "frequently tested on the AI-200 exam."

---

## Task 10: Cross-Reference Audit

- [ ] **Step 10.1:** Read the root `README.md` and verify it has been updated for AI-200 (by Chunk 1). Confirm:
  - Title references AI-200, not AZ-204
  - Exam info table shows AI-200 details
  - Domain table links to the 7 learning paths (`01-container-hosting/` through `07-observability/`)
  - Study plan references AI-200 topics
  - Official resources point to AI-200 links

  If the root README still references AZ-204, this is a Chunk 1 issue -- flag it but do not rewrite (it should already be done).

- [ ] **Step 10.2:** For each of the 7 learning path directories, read the `README.md` and verify:
  - It links to all subtopic directories that exist
  - It does not link to subtopic directories that do not exist
  - The title and description reference AI-200, not AZ-204
  - The "Files" table lists the standard 5-file pattern

  **Files to check:**
  ```
  01-container-hosting/README.md
  02-cosmos-db/README.md
  03-postgresql-vector-search/README.md
  04-azure-managed-redis/README.md
  05-backend-services/README.md
  06-secrets-and-configuration/README.md
  07-observability/README.md
  ```

- [ ] **Step 10.3:** For each subtopic directory, verify that all 5 standard files exist:
  ```bash
  # Run this check for each subtopic directory
  for dir in \
    01-container-hosting/01-container-registry \
    01-container-hosting/02-app-service-containers \
    01-container-hosting/03-container-apps \
    01-container-hosting/04-aks-deployment \
    01-container-hosting/05-aks-configuration \
    01-container-hosting/06-aks-monitoring \
    02-cosmos-db/01-cosmos-nosql-ai \
    03-postgresql-vector-search/01-postgresql-fundamentals \
    03-postgresql-vector-search/02-pgvector-embeddings \
    03-postgresql-vector-search/03-vector-search-optimization \
    04-azure-managed-redis/01-redis-data-operations \
    04-azure-managed-redis/02-redis-event-messaging \
    04-azure-managed-redis/03-redis-vector-storage \
    05-backend-services/01-service-bus \
    05-backend-services/02-event-grid \
    05-backend-services/03-azure-functions \
    06-secrets-and-configuration/01-key-vault \
    06-secrets-and-configuration/02-app-configuration \
    07-observability/01-opentelemetry \
    07-observability/02-logs-metrics-analysis; do
    echo "--- $dir ---"
    for file in README.md notes.md cheat-sheet.md practice-questions.md hands-on-lab.md; do
      if [ -f "$dir/$file" ]; then echo "  OK: $file"; else echo "  MISSING: $file"; fi
    done
  done
  ```

  Fix any missing files by creating them with appropriate content matching the established style.

- [ ] **Step 10.4:** Verify `code-examples/` directories exist where referenced. Run:
  ```bash
  # Find all references to code-examples/ in markdown files
  grep -r "code-examples" --include="*.md" -l
  ```
  For each file that references `code-examples/`, verify the directory exists. If a `code-examples/` directory is referenced but does not exist, create an empty directory with a placeholder `.gitkeep` file, or remove the reference if no code examples are needed.

- [ ] **Step 10.5:** Global consistency check -- scan all markdown files for remaining "AZ-204" references:
  ```bash
  grep -r "AZ-204" --include="*.md" -l
  ```
  Files that should still contain "AZ-204":
  - `docs/az204-to-ai200-transition.md` (the transition article references both exams by design)
  - `archive/az-204/` files (archived content is intentionally preserved as-is)
  - `docs/superpowers/specs/2026-04-17-az204-to-ai200-migration-design.md` (design spec)
  - `docs/superpowers/plans/` (plan files reference both exams)

  All other files should use "AI-200" exclusively. Fix any that still say "AZ-204."

- [ ] **Step 10.6:** Verify the `archive/az-204/` directory exists and contains:
  - `README.md` explaining what the archive is
  - `02-blob-storage/` (archived Blob Storage content)
  - `01-api-management/` (archived API Management content)
  - `02-event-hubs/` (archived Event Hubs content)
  - `03-graph-and-sas/` (archived Graph + SAS content)

  If any are missing, flag as a Chunk 1 issue.

---

## Task 11: Final Commit

- [ ] **Step 11.1:** Run `git status` to see all changed files.

- [ ] **Step 11.2:** Run `git diff` to review all changes.

- [ ] **Step 11.3:** Stage all changed files and create a single commit:
  ```bash
  git add -A
  git commit -m "Complete AI-200 migration chunk 5: expand Key Vault and App Configuration, review practice questions, cross-reference audit"
  ```
