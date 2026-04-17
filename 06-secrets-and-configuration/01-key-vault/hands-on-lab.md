# Hands-On Labs - Implement Secure Azure Solutions

## Prerequisites

- Azure subscription (free tier works)
- Azure CLI installed (`az --version`)
- .NET 8 SDK installed (`dotnet --version`)
- Visual Studio Code or Visual Studio

## Lab 1: Create Key Vault and Manage Secrets with .NET SDK

### Objective

Create an Azure Key Vault, store secrets, and retrieve them using the .NET SDK with `DefaultAzureCredential`.

### Step 1: Create Azure Resources

```bash
# Set variables
RESOURCE_GROUP="rg-az204-keyvault-lab"
LOCATION="eastus"
KEYVAULT_NAME="kv-az204-$(openssl rand -hex 4)"

# Create resource group
az group create --name $RESOURCE_GROUP --location $LOCATION

# Create Key Vault with RBAC authorization
az keyvault create \
    --name $KEYVAULT_NAME \
    --resource-group $RESOURCE_GROUP \
    --location $LOCATION \
    --enable-rbac-authorization true \
    --enable-soft-delete true \
    --retention-days 7

# Get your signed-in user object ID
USER_OBJECT_ID=$(az ad signed-in-user show --query id -o tsv)

# Assign Key Vault Administrator role to yourself
az role assignment create \
    --role "Key Vault Administrator" \
    --assignee $USER_OBJECT_ID \
    --scope $(az keyvault show --name $KEYVAULT_NAME --query id -o tsv)

echo "Key Vault name: $KEYVAULT_NAME"
```

### Step 2: Create .NET Console Application

```bash
# Create project
mkdir keyvault-lab && cd keyvault-lab
dotnet new console
dotnet add package Azure.Security.KeyVault.Secrets
dotnet add package Azure.Security.KeyVault.Keys
dotnet add package Azure.Identity
```

### Step 3: Write the Application Code

Replace the contents of `Program.cs`:

```csharp
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Azure.Security.KeyVault.Keys;
using Azure.Security.KeyVault.Keys.Cryptography;
using System.Text;

// Replace with your Key Vault name
string keyVaultName = Environment.GetEnvironmentVariable("KEYVAULT_NAME")
    ?? "your-keyvault-name";
string vaultUri = $"https://{keyVaultName}.vault.azure.net/";

var credential = new DefaultAzureCredential();

// ---- SECRET OPERATIONS ----
Console.WriteLine("=== Secret Operations ===\n");

var secretClient = new SecretClient(new Uri(vaultUri), credential);

// Create secrets
Console.WriteLine("Creating secrets...");
await secretClient.SetSecretAsync("DatabaseHost", "sql-prod-server.database.windows.net");
await secretClient.SetSecretAsync("DatabasePassword", "SuperSecret123!");
await secretClient.SetSecretAsync("ApiKey", "ak-9f8e7d6c5b4a3210");
Console.WriteLine("Secrets created.\n");

// Get a secret
Console.WriteLine("Retrieving secret...");
KeyVaultSecret secret = await secretClient.GetSecretAsync("DatabasePassword");
Console.WriteLine($"Secret '{secret.Name}' = '{secret.Value}'\n");

// List all secrets
Console.WriteLine("Listing all secrets:");
await foreach (SecretProperties sp in secretClient.GetPropertiesOfSecretsAsync())
{
    Console.WriteLine($"  - {sp.Name} (enabled: {sp.Enabled}, created: {sp.CreatedOn})");
}

// Update a secret (creates new version)
Console.WriteLine("\nUpdating DatabasePassword...");
await secretClient.SetSecretAsync("DatabasePassword", "NewPassword456!");
KeyVaultSecret updated = await secretClient.GetSecretAsync("DatabasePassword");
Console.WriteLine($"Updated value: '{updated.Value}', version: {updated.Properties.Version}");

// List versions
Console.WriteLine("\nVersions of DatabasePassword:");
await foreach (SecretProperties version in
    secretClient.GetPropertiesOfSecretVersionsAsync("DatabasePassword"))
{
    Console.WriteLine($"  Version: {version.Version}, Created: {version.CreatedOn}");
}

// Delete a secret (soft delete)
Console.WriteLine("\nDeleting ApiKey...");
var deleteOp = await secretClient.StartDeleteSecretAsync("ApiKey");
await deleteOp.WaitForCompletionAsync();
Console.WriteLine("ApiKey deleted (soft delete).");

// Recover the deleted secret
Console.WriteLine("Recovering ApiKey...");
var recoverOp = await secretClient.StartRecoverDeletedSecretAsync("ApiKey");
await recoverOp.WaitForCompletionAsync();
Console.WriteLine("ApiKey recovered.\n");

// ---- KEY OPERATIONS ----
Console.WriteLine("=== Key Operations ===\n");

var keyClient = new KeyClient(new Uri(vaultUri), credential);

// Create an RSA key
Console.WriteLine("Creating RSA key...");
var rsaKeyOptions = new CreateRsaKeyOptions("MyEncryptionKey")
{
    KeySize = 2048
};
KeyVaultKey rsaKey = await keyClient.CreateRsaKeyAsync(rsaKeyOptions);
Console.WriteLine($"Key created: {rsaKey.Name}, Type: {rsaKey.KeyType}\n");

// Encrypt and decrypt
Console.WriteLine("Encrypting data...");
var cryptoClient = new CryptographyClient(rsaKey.Id, credential);

byte[] plaintext = Encoding.UTF8.GetBytes("Hello from AI-200 lab!");
var encryptResult = await cryptoClient.EncryptAsync(EncryptionAlgorithm.RsaOaep256, plaintext);
Console.WriteLine($"Encrypted: {Convert.ToBase64String(encryptResult.Ciphertext)}");

var decryptResult = await cryptoClient.DecryptAsync(EncryptionAlgorithm.RsaOaep256, encryptResult.Ciphertext);
string decrypted = Encoding.UTF8.GetString(decryptResult.Plaintext);
Console.WriteLine($"Decrypted: {decrypted}\n");

Console.WriteLine("Lab 1 complete!");
```

### Step 4: Run the Application

```bash
# Make sure you are logged in to Azure CLI
az login

# Set the Key Vault name environment variable
export KEYVAULT_NAME="your-keyvault-name"  # Replace with actual name from Step 1

# Run the application
dotnet run
```

### Expected Output

You should see secrets being created, retrieved, listed, updated, deleted, and recovered. You should also see encryption and decryption using a Key Vault key.

---

## Lab 2: Configure Managed Identity for App Service and Access Key Vault

### Objective

Deploy an ASP.NET Core web app to Azure App Service, enable a managed identity, and use it to read secrets from Key Vault.

### Step 1: Create Azure Resources

```bash
# Set variables
RESOURCE_GROUP="rg-az204-mi-lab"
LOCATION="eastus"
KEYVAULT_NAME="kv-mi-lab-$(openssl rand -hex 4)"
APP_NAME="app-mi-lab-$(openssl rand -hex 4)"
APP_PLAN="plan-mi-lab"

# Create resource group
az group create --name $RESOURCE_GROUP --location $LOCATION

# Create Key Vault
az keyvault create \
    --name $KEYVAULT_NAME \
    --resource-group $RESOURCE_GROUP \
    --location $LOCATION \
    --enable-rbac-authorization true

# Add a secret (as admin)
USER_OBJECT_ID=$(az ad signed-in-user show --query id -o tsv)
KV_ID=$(az keyvault show --name $KEYVAULT_NAME --query id -o tsv)

az role assignment create \
    --role "Key Vault Administrator" \
    --assignee $USER_OBJECT_ID \
    --scope $KV_ID

# Wait a moment for RBAC propagation
sleep 30

az keyvault secret set \
    --vault-name $KEYVAULT_NAME \
    --name "WelcomeMessage" \
    --value "Hello from Key Vault via Managed Identity!"

# Create App Service Plan and Web App
az appservice plan create \
    --name $APP_PLAN \
    --resource-group $RESOURCE_GROUP \
    --location $LOCATION \
    --sku B1 \
    --is-linux

az webapp create \
    --name $APP_NAME \
    --resource-group $RESOURCE_GROUP \
    --plan $APP_PLAN \
    --runtime "DOTNETCORE:8.0"

# Enable system-assigned managed identity
az webapp identity assign \
    --name $APP_NAME \
    --resource-group $RESOURCE_GROUP

# Get the principal ID of the managed identity
PRINCIPAL_ID=$(az webapp identity show \
    --name $APP_NAME \
    --resource-group $RESOURCE_GROUP \
    --query principalId -o tsv)

echo "Principal ID: $PRINCIPAL_ID"

# Grant the managed identity access to Key Vault secrets
az role assignment create \
    --role "Key Vault Secrets User" \
    --assignee $PRINCIPAL_ID \
    --scope $KV_ID

# Set Key Vault URI as an app setting
az webapp config appsettings set \
    --name $APP_NAME \
    --resource-group $RESOURCE_GROUP \
    --settings KeyVault__VaultUri="https://$KEYVAULT_NAME.vault.azure.net/"

echo "App Name: $APP_NAME"
echo "Key Vault: $KEYVAULT_NAME"
```

### Step 2: Create the Web Application

```bash
mkdir mi-web-lab && cd mi-web-lab
dotnet new web
dotnet add package Azure.Security.KeyVault.Secrets
dotnet add package Azure.Identity
```

Replace `Program.cs`:

```csharp
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", async (IConfiguration config) =>
{
    string vaultUri = config["KeyVault:VaultUri"]
        ?? "https://your-vault.vault.azure.net/";

    try
    {
        var client = new SecretClient(
            new Uri(vaultUri),
            new DefaultAzureCredential());

        KeyVaultSecret secret = await client.GetSecretAsync("WelcomeMessage");

        return Results.Ok(new
        {
            message = secret.Value,
            source = "Azure Key Vault",
            identity = "Managed Identity",
            vault = vaultUri
        });
    }
    catch (Exception ex)
    {
        return Results.Problem($"Error accessing Key Vault: {ex.Message}");
    }
});

// Health check endpoint
app.MapGet("/health", () => Results.Ok("Healthy"));

app.Run();
```

### Step 3: Deploy to App Service

```bash
# Publish the application
dotnet publish -c Release -o ./publish

# Deploy using zip deploy
cd publish
zip -r ../deploy.zip .
cd ..

az webapp deployment source config-zip \
    --name $APP_NAME \
    --resource-group $RESOURCE_GROUP \
    --src deploy.zip
```

### Step 4: Test the Application

```bash
# Test the endpoint
curl https://$APP_NAME.azurewebsites.net/

# Expected response:
# {
#   "message": "Hello from Key Vault via Managed Identity!",
#   "source": "Azure Key Vault",
#   "identity": "Managed Identity",
#   "vault": "https://kv-mi-lab-xxxx.vault.azure.net/"
# }
```

### Step 5: Test Key Vault References (Alternative Approach)

```bash
# Instead of using SDK, you can use Key Vault references in App Settings
az webapp config appsettings set \
    --name $APP_NAME \
    --resource-group $RESOURCE_GROUP \
    --settings WelcomeMessage="@Microsoft.KeyVault(SecretUri=https://$KEYVAULT_NAME.vault.azure.net/secrets/WelcomeMessage/)"

# The app can now read WelcomeMessage as a regular environment variable
# No SDK code needed -- App Service resolves the reference automatically
```

---

## Lab 3: Set Up Azure App Configuration with Feature Flags

### Objective

Create an Azure App Configuration store, configure key-value pairs with labels, set up feature flags, and implement dynamic configuration refresh with a sentinel key.

### Step 1: Create Azure Resources

```bash
# Set variables
RESOURCE_GROUP="rg-az204-appconfig-lab"
LOCATION="eastus"
APPCONFIG_NAME="appconfig-lab-$(openssl rand -hex 4)"

# Create resource group
az group create --name $RESOURCE_GROUP --location $LOCATION

# Create App Configuration store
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

# Set up sentinel key for dynamic refresh
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Sentinel" --value "1" --yes

# Create feature flags
az appconfig feature set --name $APPCONFIG_NAME --feature Beta --yes
az appconfig feature enable --name $APPCONFIG_NAME --feature Beta --yes

az appconfig feature set --name $APPCONFIG_NAME --feature DarkMode --yes
# Leave DarkMode disabled

# Get the connection string
APPCONFIG_CONN=$(az appconfig credential list \
    --name $APPCONFIG_NAME \
    --resource-group $RESOURCE_GROUP \
    --query "[?name=='Primary Read Only'].connectionString" -o tsv)

echo "App Config Name: $APPCONFIG_NAME"
echo "Connection String: $APPCONFIG_CONN"
```

### Step 2: Create ASP.NET Core Web Application

```bash
mkdir appconfig-lab && cd appconfig-lab
dotnet new mvc
dotnet add package Microsoft.Azure.AppConfiguration.AspNetCore
dotnet add package Microsoft.FeatureManagement.AspNetCore
```

### Step 3: Add Configuration Model

Create `Models/AppSettings.cs`:

```csharp
namespace AppConfigLab.Models
{
    public class AppSettings
    {
        public string Title { get; set; } = "Default Title";
        public string Color { get; set; } = "white";
        public int FontSize { get; set; } = 14;
        public string Sentinel { get; set; } = "0";
    }
}
```

### Step 4: Configure Program.cs

Replace `Program.cs`:

```csharp
using Microsoft.FeatureManagement;

var builder = WebApplication.CreateBuilder(args);

// Get connection string from user secrets or environment variable
string connectionString = builder.Configuration.GetConnectionString("AppConfig")
    ?? Environment.GetEnvironmentVariable("APPCONFIG_CONNECTION_STRING")
    ?? throw new InvalidOperationException("App Configuration connection string not found.");

// Add Azure App Configuration
builder.Configuration.AddAzureAppConfiguration(options =>
{
    options.Connect(connectionString)
           // Load default (no label) values first
           .Select("App:*", LabelFilter.Null)
           // Override with environment-specific values
           .Select("App:*", builder.Environment.EnvironmentName)
           // Configure dynamic refresh using sentinel key
           .ConfigureRefresh(refresh =>
           {
               refresh.Register("App:Settings:Sentinel", refreshAll: true)
                      .SetCacheExpiration(TimeSpan.FromSeconds(10));
           })
           // Load feature flags
           .UseFeatureFlags(featureFlagOptions =>
           {
               featureFlagOptions.CacheExpirationInterval = TimeSpan.FromSeconds(10);
           })
           // Trim prefix for cleaner configuration keys
           .TrimKeyPrefix("App:");
});

builder.Services.AddControllersWithViews();

// Bind settings
builder.Services.Configure<AppConfigLab.Models.AppSettings>(
    builder.Configuration.GetSection("Settings"));

// Add Azure App Configuration middleware
builder.Services.AddAzureAppConfiguration();

// Add feature management
builder.Services.AddFeatureManagement();

var app = builder.Build();

// Enable dynamic refresh middleware
app.UseAzureAppConfiguration();

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();
app.MapDefaultControllerRoute();

app.Run();
```

### Step 5: Create the Controller

Replace `Controllers/HomeController.cs`:

```csharp
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.FeatureManagement;
using AppConfigLab.Models;

namespace AppConfigLab.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppSettings _settings;
        private readonly IFeatureManager _featureManager;

        public HomeController(
            IOptionsSnapshot<AppSettings> options,
            IFeatureManager featureManager)
        {
            _settings = options.Value;
            _featureManager = featureManager;
        }

        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = _settings.Title;
            ViewData["Color"] = _settings.Color;
            ViewData["FontSize"] = _settings.FontSize;
            ViewData["Sentinel"] = _settings.Sentinel;
            ViewData["BetaEnabled"] = await _featureManager.IsEnabledAsync("Beta");
            ViewData["DarkModeEnabled"] = await _featureManager.IsEnabledAsync("DarkMode");

            return View();
        }
    }
}
```

### Step 6: Create the View

Replace `Views/Home/Index.cshtml`:

```html
@{
    ViewData["PageTitle"] = "App Configuration Lab";
}

<div style="background-color: @ViewData["Color"]; padding: 20px; font-size: @(ViewData["FontSize"])px;">
    <h1>@ViewData["Title"]</h1>
    <p>Background Color: @ViewData["Color"]</p>
    <p>Font Size: @ViewData["FontSize"]px</p>
    <p>Sentinel Value: @ViewData["Sentinel"]</p>

    <h2>Feature Flags</h2>
    <ul>
        <li>Beta: <strong>@(((bool)ViewData["BetaEnabled"]!) ? "ENABLED" : "DISABLED")</strong></li>
        <li>Dark Mode: <strong>@(((bool)ViewData["DarkModeEnabled"]!) ? "ENABLED" : "DISABLED")</strong></li>
    </ul>
</div>

<hr />
<h3>Test Dynamic Refresh</h3>
<p>Update values in App Configuration, then update the sentinel key to trigger a refresh:</p>
<pre>
az appconfig kv set --name YOUR_CONFIG --key "App:Settings:Color" --value "yellow" --yes
az appconfig kv set --name YOUR_CONFIG --key "App:Settings:Sentinel" --value "2" --yes
</pre>
<p>Refresh this page after 10 seconds to see the updated values.</p>
```

### Step 7: Run Locally

```bash
# Set the connection string as an environment variable
export APPCONFIG_CONNECTION_STRING="your-connection-string-from-step-1"

# Or use .NET user secrets
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:AppConfig" "your-connection-string"

# Run the application (in Development mode)
ASPNETCORE_ENVIRONMENT=Development dotnet run
```

### Step 8: Test Dynamic Refresh

With the app running, update values and observe changes:

```bash
# Update configuration values
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Color" --value "yellow" --yes
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:FontSize" --value "20" --yes

# Trigger refresh by updating sentinel key
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Sentinel" --value "2" --yes

# Wait 10 seconds (cache expiration), then refresh the browser
# Values should update WITHOUT restarting the application
```

### Step 9: Test Feature Flags

```bash
# Enable DarkMode feature
az appconfig feature enable --name $APPCONFIG_NAME --feature DarkMode --yes

# Wait 10 seconds, then refresh the browser
# DarkMode should now show as ENABLED

# Disable Beta feature
az appconfig feature disable --name $APPCONFIG_NAME --feature Beta --yes

# Refresh and verify
```

---

## Lab 4: Configure Secret Rotation with Event Grid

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

---

## Cleanup

Remove all resources created during the labs:

```bash
# Lab 1
az group delete --name rg-az204-keyvault-lab --yes --no-wait

# Lab 2
az group delete --name rg-az204-mi-lab --yes --no-wait

# Lab 3
az group delete --name rg-az204-appconfig-lab --yes --no-wait

# Lab 4
az group delete --name rg-ai200-rotation-lab --yes --no-wait
```

Remove local project directories:

```bash
rm -rf keyvault-lab mi-web-lab appconfig-lab rotation-function
```

---

## Key Takeaways

1. **DefaultAzureCredential** works seamlessly in both local development (Azure CLI) and Azure (managed identity)
2. **Managed identities** eliminate credential management -- no secrets to rotate or store
3. **Key Vault references** in App Service resolve automatically with just the **Get** permission
4. **Sentinel keys** enable atomic configuration refresh without polling every individual key
5. **Feature flags** can be toggled in App Configuration without redeploying your application
6. **Labels** in App Configuration provide a clean way to manage environment-specific settings
