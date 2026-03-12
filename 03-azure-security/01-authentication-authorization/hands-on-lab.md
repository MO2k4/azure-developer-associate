# Hands-On Labs: User Authentication and Authorization

---

## Prerequisites

- Azure subscription (free tier is sufficient)
- .NET 8 SDK installed
- Azure CLI installed and signed in (`az login`)
- Visual Studio 2022 or VS Code with C# Dev Kit

---

## Lab 1: Register an App in Microsoft Entra ID and Implement MSAL Authentication

### Objective
Register an application in Microsoft Entra ID, configure permissions, and use MSAL to acquire tokens interactively and silently in a .NET console application.

### Part A: Register the Application (Portal)

1. Navigate to the **Azure Portal** > **Microsoft Entra ID** > **App registrations**

2. Click **New registration**:
   - **Name**: `AZ204-MSAL-Lab`
   - **Supported account types**: Accounts in this organizational directory only (single tenant)
   - **Redirect URI**: Platform = **Public client/native (mobile & desktop)**, URI = `http://localhost`

3. Click **Register**

4. Note the following values from the **Overview** page:
   - **Application (client) ID**: `<your-client-id>`
   - **Directory (tenant) ID**: `<your-tenant-id>`

5. Navigate to **API permissions** > **Add a permission**:
   - Select **Microsoft Graph**
   - Select **Delegated permissions**
   - Add: `User.Read`, `Mail.Read`
   - Click **Add permissions**

6. (Optional) Click **Grant admin consent** if you are a tenant admin

### Part A: Register the Application (CLI Alternative)

```bash
# Create the app registration
az ad app create \
  --display-name "AZ204-MSAL-Lab" \
  --sign-in-audience AzureADMyOrg \
  --public-client-redirect-uris http://localhost

# Note the appId from the output
APP_ID=$(az ad app list --display-name "AZ204-MSAL-Lab" --query "[0].appId" -o tsv)
echo "Client ID: $APP_ID"

# Get tenant ID
TENANT_ID=$(az account show --query tenantId -o tsv)
echo "Tenant ID: $TENANT_ID"

# Add Microsoft Graph User.Read permission (delegated)
# Microsoft Graph app ID: 00000003-0000-0000-c000-000000000000
# User.Read permission ID: e1fe6dd8-ba31-4d61-89e7-88639da4683d
az ad app permission add \
  --id $APP_ID \
  --api 00000003-0000-0000-c000-000000000000 \
  --api-permissions e1fe6dd8-ba31-4d61-89e7-88639da4683d=Scope

# Grant admin consent (requires admin role)
az ad app permission admin-consent --id $APP_ID
```

### Part B: Create the Console Application

```bash
# Create and set up the project
mkdir az204-msal-lab && cd az204-msal-lab
dotnet new console
dotnet add package Microsoft.Identity.Client
```

Replace the contents of `Program.cs`:

```csharp
using Microsoft.Identity.Client;
using System.Net.Http.Headers;

// Replace with your values from the app registration
string clientId = "<your-client-id>";
string tenantId = "<your-tenant-id>";
string[] scopes = { "User.Read", "Mail.Read" };

// Step 1: Create the PublicClientApplication
var app = PublicClientApplicationBuilder
    .Create(clientId)
    .WithAuthority(AzureCloudInstance.AzurePublic, tenantId)
    .WithRedirectUri("http://localhost")
    .Build();

// Step 2: Acquire token (silent with interactive fallback)
AuthenticationResult result;
try
{
    var accounts = await app.GetAccountsAsync();
    result = await app.AcquireTokenSilent(scopes, accounts.FirstOrDefault())
        .ExecuteAsync();
    Console.WriteLine("Token acquired silently from cache.");
}
catch (MsalUiRequiredException)
{
    Console.WriteLine("No cached token found. Opening browser for sign-in...");
    result = await app.AcquireTokenInteractive(scopes)
        .WithPrompt(Prompt.SelectAccount)
        .ExecuteAsync();
}

// Step 3: Display token information
Console.WriteLine($"\nAuthenticated as: {result.Account.Username}");
Console.WriteLine($"Token expires: {result.ExpiresOn}");
Console.WriteLine($"Scopes: {string.Join(", ", result.Scopes)}");
Console.WriteLine($"Access token (first 50 chars): {result.AccessToken[..50]}...");

// Step 4: Call Microsoft Graph using the access token
using var httpClient = new HttpClient();
httpClient.DefaultRequestHeaders.Authorization =
    new AuthenticationHeaderValue("Bearer", result.AccessToken);

var response = await httpClient.GetAsync("https://graph.microsoft.com/v1.0/me");
var content = await response.Content.ReadAsStringAsync();
Console.WriteLine($"\nGraph /me response:\n{content}");

// Step 5: Try silent acquisition again (should succeed from cache)
Console.WriteLine("\n--- Attempting silent token acquisition ---");
var accounts2 = await app.GetAccountsAsync();
var result2 = await app.AcquireTokenSilent(scopes, accounts2.FirstOrDefault())
    .ExecuteAsync();
Console.WriteLine($"Silent acquisition succeeded! Same token: {result.AccessToken == result2.AccessToken}");
```

### Part C: Run and Test

```bash
dotnet run
```

Expected behavior:
1. A browser window opens for sign-in
2. After signing in, the console displays your user information
3. The second silent acquisition succeeds without opening the browser

### Verification Checklist

- [ ] App registration created with correct redirect URI
- [ ] Interactive login opens browser and returns token
- [ ] Microsoft Graph /me endpoint returns your profile
- [ ] Silent token acquisition succeeds on second attempt

---

## Lab 2: Call Microsoft Graph API from a Console App

### Objective
Use the Microsoft Graph .NET SDK to perform common operations: read user profile, list users, and send an email.

### Part A: Set Up the Application

Use the same app registration from Lab 1, but add the `Mail.Send` permission:

**Portal**: App registrations > AZ204-MSAL-Lab > API permissions > Add a permission > Microsoft Graph > Delegated > `Mail.Send`

**CLI**:
```bash
# Mail.Send permission ID: e383f46e-2787-4529-855e-0e479a3ffbd0
az ad app permission add \
  --id $APP_ID \
  --api 00000003-0000-0000-c000-000000000000 \
  --api-permissions e383f46e-2787-4529-855e-0e479a3ffbd0=Scope
```

### Part B: Create the Project

```bash
mkdir az204-graph-lab && cd az204-graph-lab
dotnet new console
dotnet add package Microsoft.Graph
dotnet add package Azure.Identity
```

Replace `Program.cs`:

```csharp
using Azure.Identity;
using Microsoft.Graph;
using Microsoft.Graph.Models;
using Microsoft.Graph.Me.SendMail;

string clientId = "<your-client-id>";
string tenantId = "<your-tenant-id>";
string[] scopes = { "User.Read", "Mail.Read", "Mail.Send" };

// Create the Graph client with interactive browser authentication
var credential = new InteractiveBrowserCredential(
    new InteractiveBrowserCredentialOptions
    {
        TenantId = tenantId,
        ClientId = clientId,
        RedirectUri = new Uri("http://localhost")
    });

var graphClient = new GraphServiceClient(credential, scopes);

// --- Exercise 1: Get My Profile ---
Console.WriteLine("=== My Profile ===");
var me = await graphClient.Me.GetAsync(config =>
{
    config.QueryParameters.Select = new[]
    {
        "displayName", "mail", "jobTitle", "department", "officeLocation"
    };
});

Console.WriteLine($"Name: {me?.DisplayName}");
Console.WriteLine($"Email: {me?.Mail}");
Console.WriteLine($"Job Title: {me?.JobTitle}");
Console.WriteLine($"Department: {me?.Department}");

// --- Exercise 2: List Users (top 5) ---
Console.WriteLine("\n=== Users (Top 5) ===");
try
{
    var users = await graphClient.Users.GetAsync(config =>
    {
        config.QueryParameters.Select = new[] { "displayName", "mail" };
        config.QueryParameters.Top = 5;
        config.QueryParameters.Orderby = new[] { "displayName" };
    });

    if (users?.Value != null)
    {
        foreach (var user in users.Value)
        {
            Console.WriteLine($"  {user.DisplayName} - {user.Mail}");
        }
    }
}
catch (Exception ex)
{
    Console.WriteLine($"  (Listing users may require additional permissions: {ex.Message})");
}

// --- Exercise 3: Read Recent Messages ---
Console.WriteLine("\n=== Recent Messages (Top 3) ===");
var messages = await graphClient.Me.Messages.GetAsync(config =>
{
    config.QueryParameters.Select = new[]
    {
        "subject", "from", "receivedDateTime"
    };
    config.QueryParameters.Top = 3;
    config.QueryParameters.Orderby = new[] { "receivedDateTime desc" };
});

if (messages?.Value != null)
{
    foreach (var msg in messages.Value)
    {
        Console.WriteLine($"  [{msg.ReceivedDateTime}] {msg.From?.EmailAddress?.Address}: {msg.Subject}");
    }
}

// --- Exercise 4: Send an Email ---
Console.WriteLine("\n=== Send Email ===");
Console.Write("Send a test email to yourself? (y/n): ");
if (Console.ReadLine()?.ToLower() == "y")
{
    var sendMailBody = new SendMailPostRequestBody
    {
        Message = new Message
        {
            Subject = "AZ-204 Lab Test - Microsoft Graph",
            Body = new ItemBody
            {
                ContentType = BodyType.Text,
                Content = "This email was sent from the AZ-204 Microsoft Graph lab exercise."
            },
            ToRecipients = new List<Recipient>
            {
                new Recipient
                {
                    EmailAddress = new EmailAddress
                    {
                        Address = me?.Mail  // Send to yourself
                    }
                }
            }
        },
        SaveToSentItems = true
    };

    await graphClient.Me.SendMail.PostAsync(sendMailBody);
    Console.WriteLine("  Email sent successfully! Check your inbox.");
}

Console.WriteLine("\nLab complete.");
```

### Part C: Run and Test

```bash
dotnet run
```

### Verification Checklist

- [ ] User profile retrieved with $select parameters
- [ ] Users listed with $top and $orderby
- [ ] Recent messages retrieved and displayed
- [ ] Test email sent and received

---

## Lab 3: Create and Test SAS Tokens for Blob Storage

### Objective
Create a storage account, upload a blob, and generate all three types of SAS tokens to access it.

### Part A: Set Up Azure Resources

```bash
# Variables
RESOURCE_GROUP="az204-sas-lab-rg"
STORAGE_ACCOUNT="az204saslab$RANDOM"
CONTAINER_NAME="sastest"
LOCATION="eastus"

# Create resource group
az group create --name $RESOURCE_GROUP --location $LOCATION

# Create storage account
az storage account create \
  --name $STORAGE_ACCOUNT \
  --resource-group $RESOURCE_GROUP \
  --location $LOCATION \
  --sku Standard_LRS \
  --kind StorageV2

# Get connection string and key
CONNECTION_STRING=$(az storage account show-connection-string \
  --name $STORAGE_ACCOUNT \
  --resource-group $RESOURCE_GROUP \
  --query connectionString -o tsv)

ACCOUNT_KEY=$(az storage account keys list \
  --account-name $STORAGE_ACCOUNT \
  --resource-group $RESOURCE_GROUP \
  --query "[0].value" -o tsv)

# Create a container
az storage container create \
  --name $CONTAINER_NAME \
  --connection-string $CONNECTION_STRING

# Upload a test blob
echo "Hello from AZ-204 SAS Lab!" > /tmp/test-blob.txt
az storage blob upload \
  --container-name $CONTAINER_NAME \
  --name "test-blob.txt" \
  --file /tmp/test-blob.txt \
  --connection-string $CONNECTION_STRING

echo "Storage Account: $STORAGE_ACCOUNT"
echo "Connection String: $CONNECTION_STRING"
echo "Account Key: $ACCOUNT_KEY"
```

### Part B: Create the Console Application

```bash
mkdir az204-sas-lab && cd az204-sas-lab
dotnet new console
dotnet add package Azure.Storage.Blobs
dotnet add package Azure.Identity
```

Replace `Program.cs`:

```csharp
using Azure.Identity;
using Azure.Storage;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;

// Replace with your values
string accountName = "<your-storage-account>";
string accountKey = "<your-account-key>";
string connectionString = "<your-connection-string>";
string containerName = "sastest";
string blobName = "test-blob.txt";

// ========================================================
// Exercise 1: Generate an Account SAS
// ========================================================
Console.WriteLine("=== Exercise 1: Account SAS ===");

var sharedKeyCredential = new StorageSharedKeyCredential(accountName, accountKey);
var accountSasBuilder = new AccountSasBuilder
{
    Services = AccountSasServices.Blobs,
    ResourceTypes = AccountSasResourceTypes.Object | AccountSasResourceTypes.Container,
    ExpiresOn = DateTimeOffset.UtcNow.AddHours(1),
    Protocol = SasProtocol.Https
};
accountSasBuilder.SetPermissions(AccountSasPermissions.Read | AccountSasPermissions.List);

string accountSas = accountSasBuilder.ToSasQueryParameters(sharedKeyCredential).ToString();
Console.WriteLine($"Account SAS: ?{accountSas[..50]}...");

// Test it: list blobs using account SAS
var accountSasClient = new BlobServiceClient(
    new Uri($"https://{accountName}.blob.core.windows.net?{accountSas}"));
var containerRef = accountSasClient.GetBlobContainerClient(containerName);

Console.WriteLine("Blobs (via Account SAS):");
await foreach (var blob in containerRef.GetBlobsAsync())
{
    Console.WriteLine($"  - {blob.Name} ({blob.Properties.ContentLength} bytes)");
}

// ========================================================
// Exercise 2: Generate a Service SAS
// ========================================================
Console.WriteLine("\n=== Exercise 2: Service SAS ===");

var serviceSasBuilder = new BlobSasBuilder
{
    BlobContainerName = containerName,
    BlobName = blobName,
    Resource = "b",
    ExpiresOn = DateTimeOffset.UtcNow.AddHours(1),
    Protocol = SasProtocol.Https
};
serviceSasBuilder.SetPermissions(BlobSasPermissions.Read);

string serviceSas = serviceSasBuilder.ToSasQueryParameters(sharedKeyCredential).ToString();
string blobSasUri = $"https://{accountName}.blob.core.windows.net/{containerName}/{blobName}?{serviceSas}";
Console.WriteLine($"Service SAS URI: {blobSasUri[..80]}...");

// Test it: download blob using service SAS
var serviceSasClient = new BlobClient(new Uri(blobSasUri));
var downloadResult = await serviceSasClient.DownloadContentAsync();
Console.WriteLine($"Blob content: {downloadResult.Value.Content}");

// ========================================================
// Exercise 3: Generate a User Delegation SAS
// ========================================================
Console.WriteLine("\n=== Exercise 3: User Delegation SAS ===");

// First, assign yourself the Storage Blob Data Contributor role
Console.WriteLine("Ensure you have 'Storage Blob Data Contributor' role on the storage account.");
Console.WriteLine("You can assign it with:");
Console.WriteLine($"  az role assignment create --role 'Storage Blob Data Contributor' \\");
Console.WriteLine($"    --assignee <your-email> \\");
Console.WriteLine($"    --scope /subscriptions/<sub-id>/resourceGroups/<rg>/providers/Microsoft.Storage/storageAccounts/{accountName}");
Console.WriteLine();

try
{
    // Authenticate with Entra ID
    var credential = new DefaultAzureCredential();
    var blobServiceClient = new BlobServiceClient(
        new Uri($"https://{accountName}.blob.core.windows.net"), credential);

    // Get user delegation key
    var userDelegationKey = await blobServiceClient.GetUserDelegationKeyAsync(
        DateTimeOffset.UtcNow.AddMinutes(-5),
        DateTimeOffset.UtcNow.AddHours(1));

    // Build the SAS
    var userSasBuilder = new BlobSasBuilder
    {
        BlobContainerName = containerName,
        BlobName = blobName,
        Resource = "b",
        ExpiresOn = DateTimeOffset.UtcNow.AddHours(1),
        Protocol = SasProtocol.Https
    };
    userSasBuilder.SetPermissions(BlobSasPermissions.Read);

    var blobUriBuilder = new BlobUriBuilder(
        new Uri($"https://{accountName}.blob.core.windows.net/{containerName}/{blobName}"))
    {
        Sas = userSasBuilder.ToSasQueryParameters(userDelegationKey.Value, accountName)
    };

    string userDelegationSasUri = blobUriBuilder.ToUri().ToString();
    Console.WriteLine($"User Delegation SAS URI: {userDelegationSasUri[..80]}...");

    // Test it
    var userSasClient = new BlobClient(new Uri(userDelegationSasUri));
    var userDlResult = await userSasClient.DownloadContentAsync();
    Console.WriteLine($"Blob content (via User Delegation SAS): {userDlResult.Value.Content}");
}
catch (Exception ex)
{
    Console.WriteLine($"User Delegation SAS failed: {ex.Message}");
    Console.WriteLine("Make sure you have the 'Storage Blob Data Contributor' role assigned.");
}

// ========================================================
// Exercise 4: Stored Access Policy
// ========================================================
Console.WriteLine("\n=== Exercise 4: Stored Access Policy ===");

var containerClient = new BlobContainerClient(connectionString, containerName);

// Create a stored access policy
var policies = new List<BlobSignedIdentifier>
{
    new BlobSignedIdentifier
    {
        Id = "readonlypolicy",
        AccessPolicy = new BlobAccessPolicy
        {
            ExpiresOn = DateTimeOffset.UtcNow.AddHours(2),
            Permissions = "rl"
        }
    }
};

await containerClient.SetAccessPolicyAsync(permissions: policies);
Console.WriteLine("Stored access policy 'readonlypolicy' created.");

// Generate SAS using the stored access policy
var policySasBuilder = new BlobSasBuilder
{
    BlobContainerName = containerName,
    BlobName = blobName,
    Resource = "b",
    Identifier = "readonlypolicy"
};

string policySas = policySasBuilder.ToSasQueryParameters(sharedKeyCredential).ToString();
string policySasUri = $"https://{accountName}.blob.core.windows.net/{containerName}/{blobName}?{policySas}";
Console.WriteLine($"Policy SAS URI: {policySasUri[..80]}...");

// Test it
var policySasClient = new BlobClient(new Uri(policySasUri));
var policyResult = await policySasClient.DownloadContentAsync();
Console.WriteLine($"Blob content (via Policy SAS): {policyResult.Value.Content}");

// Revoke the policy
Console.Write("\nRevoke the stored access policy? (y/n): ");
if (Console.ReadLine()?.ToLower() == "y")
{
    await containerClient.SetAccessPolicyAsync(permissions: new List<BlobSignedIdentifier>());
    Console.WriteLine("Policy revoked. The SAS token is now invalid.");

    // Verify revocation
    try
    {
        var revokedClient = new BlobClient(new Uri(policySasUri));
        await revokedClient.DownloadContentAsync();
    }
    catch (Azure.RequestFailedException ex)
    {
        Console.WriteLine($"Expected error after revocation: {ex.ErrorCode} - {ex.Message}");
    }
}

Console.WriteLine("\nLab complete.");
```

### Part C: Assign RBAC Role (Required for Exercise 3)

```bash
# Get your user's object ID
USER_ID=$(az ad signed-in-user show --query id -o tsv)

# Get the storage account resource ID
STORAGE_ID=$(az storage account show \
  --name $STORAGE_ACCOUNT \
  --resource-group $RESOURCE_GROUP \
  --query id -o tsv)

# Assign Storage Blob Data Contributor role
az role assignment create \
  --role "Storage Blob Data Contributor" \
  --assignee $USER_ID \
  --scope $STORAGE_ID

# Wait a minute for the role assignment to propagate
echo "Role assigned. Wait 1-2 minutes for propagation before running Exercise 3."
```

### Part D: Run and Test

```bash
dotnet run
```

### Verification Checklist

- [ ] Account SAS generated and used to list blobs
- [ ] Service SAS generated and used to download blob
- [ ] User delegation SAS generated and used to download blob (requires RBAC)
- [ ] Stored access policy created and used to generate SAS
- [ ] Policy revocation confirmed (SAS becomes invalid)

---

## Cleanup

Remove all resources created during the labs:

```bash
# Delete the Azure resource group (removes storage account and all data)
az group delete --name az204-sas-lab-rg --yes --no-wait

# Delete the app registration
APP_ID=$(az ad app list --display-name "AZ204-MSAL-Lab" --query "[0].appId" -o tsv)
az ad app delete --id $APP_ID

# Clean up local project directories
rm -rf az204-msal-lab az204-graph-lab az204-sas-lab /tmp/test-blob.txt

echo "Cleanup complete."
```
