# AI-200 Migration — Chunk 5: App Configuration Expansion (split from chunk5-polish)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Expand App Configuration content with AI-200-specific topics, review practice questions for exam relevance, and cross-reference content for consistency.

**Architecture:** Targeted additions to App Configuration topic, then a polish sweep across its supporting files. No new topics created.

**Tech Stack:** Markdown, C#, Azure CLI

**Dependencies:** Chunks 1-4 must be completed first — all content must be in place before the polish pass.

---

## Task 5: App Configuration Expansion — notes.md

**File:** `06-secrets-and-configuration/02-app-configuration/notes.md`

- [ ] **Step 5.1:** Read the existing `06-secrets-and-configuration/02-app-configuration/notes.md` to understand current content and find insertion points.

- [ ] **Step 5.2:** Insert the following content at the end of the file (or expand existing sections if they are thin). If there are already thin Feature Flags or Labels sections from migration, replace them with this expanded content.

**Content to add:**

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
    --filters '{"key":"App:*","label":"Production"}'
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

---

## Task 6: App Configuration Expansion — cheat-sheet.md

**File:** `06-secrets-and-configuration/02-app-configuration/cheat-sheet.md`

- [ ] **Step 6.1:** Read the existing `06-secrets-and-configuration/02-app-configuration/cheat-sheet.md`.

- [ ] **Step 6.2:** Insert the following content before the "Exam Gotchas" section (or at the end).

**Content to add:**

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

## Task 7: App Configuration Expansion — practice-questions.md

**File:** `06-secrets-and-configuration/02-app-configuration/practice-questions.md`

- [ ] **Step 7.1:** Read the existing `06-secrets-and-configuration/02-app-configuration/practice-questions.md`.

- [ ] **Step 7.2:** Append the following 4 new questions (adjust numbering).

**Content to add:**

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

---

## Task 8: App Configuration Expansion — hands-on-lab.md

**File:** `06-secrets-and-configuration/02-app-configuration/hands-on-lab.md`

- [ ] **Step 8.1:** Read the existing `06-secrets-and-configuration/02-app-configuration/hands-on-lab.md`.

- [ ] **Step 8.2:** Append the following lab exercise (before any Cleanup section).

**Content to add:**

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
