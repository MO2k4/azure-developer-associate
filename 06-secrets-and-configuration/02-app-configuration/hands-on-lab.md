# Hands-On Lab - Azure App Configuration

## Prerequisites

- Azure subscription (free tier works)
- Azure CLI installed (`az --version`)
- .NET 8 SDK installed (`dotnet --version`)
- Visual Studio Code or Visual Studio

## Lab: Set Up Azure App Configuration with Feature Flags

### Objective

Create an Azure App Configuration store, configure key-value pairs with labels, set up feature flags, and implement dynamic configuration refresh with a sentinel key.

### Step 1: Create Azure Resources

```bash
RESOURCE_GROUP="rg-ai200-appconfig-lab"
LOCATION="eastus"
APPCONFIG_NAME="appconfig-lab-$(openssl rand -hex 4)"

az group create --name $RESOURCE_GROUP --location $LOCATION

az appconfig create \
    --name $APPCONFIG_NAME \
    --resource-group $RESOURCE_GROUP \
    --location $LOCATION \
    --sku Standard

# Add key-value pairs with labels
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Title" --value "My App (Default)" --yes
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Title" --value "My App (Dev)" --label Development --yes
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Title" --value "My App (Prod)" --label Production --yes

az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Color" --value "white" --yes
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Color" --value "green" --label Development --yes
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Color" --value "blue" --label Production --yes

az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:FontSize" --value "14" --yes

# Set up sentinel key
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Sentinel" --value "1" --yes

# Create feature flags
az appconfig feature set --name $APPCONFIG_NAME --feature Beta --yes
az appconfig feature enable --name $APPCONFIG_NAME --feature Beta --yes
az appconfig feature set --name $APPCONFIG_NAME --feature DarkMode --yes

APPCONFIG_CONN=$(az appconfig credential list \
    --name $APPCONFIG_NAME \
    --resource-group $RESOURCE_GROUP \
    --query "[?name=='Primary Read Only'].connectionString" -o tsv)

echo "Connection String: $APPCONFIG_CONN"
```

### Step 2: Create ASP.NET Core Web Application

```bash
mkdir appconfig-lab && cd appconfig-lab
dotnet new mvc
dotnet add package Microsoft.Azure.AppConfiguration.AspNetCore
dotnet add package Microsoft.FeatureManagement.AspNetCore
```

(See the AI-200 study guide for updated code examples in later chunks.)

### Step 3: Test Dynamic Refresh

```bash
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Color" --value "yellow" --yes
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Sentinel" --value "2" --yes
# Wait 10 seconds, then refresh the browser
```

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

---

### Cleanup

```bash
az group delete --name rg-ai200-appconfig-lab --yes --no-wait
az group delete --name rg-ai200-featureflags-lab --yes --no-wait
```
