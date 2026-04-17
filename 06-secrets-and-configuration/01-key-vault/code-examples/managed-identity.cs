// =============================================================================
// Managed Identity Examples - AZ-204 Exam Code Examples
// =============================================================================
// NuGet Packages Required:
//   Azure.Identity
//   Azure.Security.KeyVault.Secrets
//   Azure.Storage.Blobs
//   Microsoft.Data.SqlClient
// =============================================================================

using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Azure.Storage.Blobs;
using Microsoft.Data.SqlClient;
using System;
using System.Threading.Tasks;

namespace AZ204.Security.ManagedIdentityExamples
{
    // =========================================================================
    // 1. DefaultAzureCredential - RECOMMENDED APPROACH
    // =========================================================================
    public class DefaultCredentialExamples
    {
        // --- Basic usage (works in Azure and locally) ---
        public async Task BasicUsageAsync()
        {
            // DefaultAzureCredential tries credentials in this order:
            // 1. EnvironmentCredential (AZURE_CLIENT_ID, AZURE_TENANT_ID, AZURE_CLIENT_SECRET)
            // 2. WorkloadIdentityCredential (Kubernetes)
            // 3. ManagedIdentityCredential (Azure-hosted resources)
            // 4. AzureCLICredential (az login)
            // 5. AzurePowerShellCredential (Connect-AzAccount)
            // 6. AzureDeveloperCliCredential (azd auth login)
            // 7. InteractiveBrowserCredential (if enabled)

            var credential = new DefaultAzureCredential();

            // Use with any Azure SDK client
            var secretClient = new SecretClient(
                new Uri("https://mykeyvault.vault.azure.net/"),
                credential);

            var blobClient = new BlobServiceClient(
                new Uri("https://mystorage.blob.core.windows.net/"),
                credential);
        }

        // --- DefaultAzureCredential with options ---
        public void WithOptions()
        {
            var options = new DefaultAzureCredentialOptions
            {
                // Specify a user-assigned managed identity by client ID
                ManagedIdentityClientId = "00000000-0000-0000-0000-000000000000",

                // Exclude credential types you don't need (improves performance)
                ExcludeEnvironmentCredential = false,
                ExcludeManagedIdentityCredential = false,
                ExcludeAzureCliCredential = true,
                ExcludeAzurePowerShellCredential = true,
                ExcludeInteractiveBrowserCredential = true,

                // Specify tenant for multi-tenant scenarios
                TenantId = "your-tenant-id"
            };

            var credential = new DefaultAzureCredential(options);
        }

        // --- Explicit ManagedIdentityCredential ---
        public void ExplicitManagedIdentity()
        {
            // System-assigned managed identity (no parameters)
            var systemAssigned = new ManagedIdentityCredential();

            // User-assigned managed identity (specify client ID)
            var userAssigned = new ManagedIdentityCredential(
                "00000000-0000-0000-0000-000000000000"); // client ID of user-assigned MI
        }
    }

    // =========================================================================
    // 2. ACCESSING KEY VAULT WITH MANAGED IDENTITY
    // =========================================================================
    public class KeyVaultWithManagedIdentity
    {
        // --- System-assigned identity ---
        public async Task<string> GetSecretWithSystemAssignedIdentityAsync()
        {
            // DefaultAzureCredential automatically uses the system-assigned identity
            // when running in Azure (App Service, VM, Functions, etc.)
            var client = new SecretClient(
                new Uri("https://mykeyvault.vault.azure.net/"),
                new DefaultAzureCredential());

            KeyVaultSecret secret = await client.GetSecretAsync("MySecret");
            return secret.Value;
        }

        // --- User-assigned identity ---
        public async Task<string> GetSecretWithUserAssignedIdentityAsync()
        {
            // Specify the client ID of the user-assigned managed identity
            var options = new DefaultAzureCredentialOptions
            {
                ManagedIdentityClientId = "00000000-0000-0000-0000-000000000000"
            };

            var client = new SecretClient(
                new Uri("https://mykeyvault.vault.azure.net/"),
                new DefaultAzureCredential(options));

            KeyVaultSecret secret = await client.GetSecretAsync("MySecret");
            return secret.Value;
        }

        // --- Or use ManagedIdentityCredential directly ---
        public async Task<string> GetSecretExplicitAsync()
        {
            // User-assigned: pass the client ID
            var credential = new ManagedIdentityCredential("00000000-0000-0000-0000-000000000000");

            var client = new SecretClient(
                new Uri("https://mykeyvault.vault.azure.net/"),
                credential);

            KeyVaultSecret secret = await client.GetSecretAsync("MySecret");
            return secret.Value;
        }
    }

    // =========================================================================
    // 3. ACCESSING AZURE STORAGE WITH MANAGED IDENTITY
    // =========================================================================
    public class StorageWithManagedIdentity
    {
        // --- Access Blob Storage ---
        public async Task AccessBlobStorageAsync()
        {
            // The managed identity needs the "Storage Blob Data Reader" or
            // "Storage Blob Data Contributor" role on the storage account
            var credential = new DefaultAzureCredential();

            var blobServiceClient = new BlobServiceClient(
                new Uri("https://mystorageaccount.blob.core.windows.net/"),
                credential);

            // List containers
            await foreach (var container in blobServiceClient.GetBlobContainersAsync())
            {
                Console.WriteLine($"Container: {container.Name}");
            }

            // Access a specific blob
            var containerClient = blobServiceClient.GetBlobContainerClient("mycontainer");
            var blobClient = containerClient.GetBlobClient("myfile.txt");

            var response = await blobClient.DownloadContentAsync();
            string content = response.Value.Content.ToString();
            Console.WriteLine($"Blob content: {content}");
        }

        // --- Upload to Blob Storage ---
        public async Task UploadBlobAsync()
        {
            // Requires "Storage Blob Data Contributor" role
            var blobServiceClient = new BlobServiceClient(
                new Uri("https://mystorageaccount.blob.core.windows.net/"),
                new DefaultAzureCredential());

            var containerClient = blobServiceClient.GetBlobContainerClient("mycontainer");
            var blobClient = containerClient.GetBlobClient("newfile.txt");

            using var stream = new System.IO.MemoryStream(
                System.Text.Encoding.UTF8.GetBytes("Hello from managed identity!"));

            await blobClient.UploadAsync(stream, overwrite: true);
        }
    }

    // =========================================================================
    // 4. ACCESSING SQL DATABASE WITH MANAGED IDENTITY
    // =========================================================================
    public class SqlWithManagedIdentity
    {
        // --- Connect to Azure SQL with managed identity ---
        public async Task AccessSqlDatabaseAsync()
        {
            // Prerequisites:
            // 1. The managed identity must be added as a user in the SQL database
            // 2. Appropriate SQL roles must be granted
            //
            // SQL commands to set up (run as SQL admin):
            //   CREATE USER [your-app-name] FROM EXTERNAL PROVIDER;
            //   ALTER ROLE db_datareader ADD MEMBER [your-app-name];
            //   ALTER ROLE db_datawriter ADD MEMBER [your-app-name];

            // Connection string WITHOUT username/password
            string connectionString =
                "Server=tcp:myserver.database.windows.net,1433;" +
                "Database=mydb;" +
                "Authentication=Active Directory Default;";
                // "Active Directory Default" uses DefaultAzureCredential internally

            using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();

            using var command = new SqlCommand("SELECT TOP 10 * FROM Products", connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                Console.WriteLine($"Product: {reader["Name"]}");
            }
        }

        // --- Alternative: Get token manually ---
        public async Task AccessSqlWithTokenAsync()
        {
            var credential = new DefaultAzureCredential();

            // Get token for Azure SQL (resource URI)
            var tokenResult = await credential.GetTokenAsync(
                new Azure.Core.TokenRequestContext(
                    new[] { "https://database.windows.net/.default" }));

            string connectionString =
                "Server=tcp:myserver.database.windows.net,1433;" +
                "Database=mydb;";

            using var connection = new SqlConnection(connectionString);
            connection.AccessToken = tokenResult.Token;

            await connection.OpenAsync();

            using var command = new SqlCommand("SELECT 1", connection);
            var result = await command.ExecuteScalarAsync();
            Console.WriteLine($"Result: {result}");
        }
    }

    // =========================================================================
    // 5. ARM TEMPLATE / BICEP - IDENTITY CONFIGURATION
    // =========================================================================
    //
    // System-assigned identity in ARM template:
    // {
    //   "type": "Microsoft.Web/sites",
    //   "apiVersion": "2022-03-01",
    //   "name": "[parameters('appName')]",
    //   "location": "[resourceGroup().location]",
    //   "identity": {
    //     "type": "SystemAssigned"
    //   },
    //   "properties": { ... }
    // }
    //
    // User-assigned identity in ARM template:
    // {
    //   "type": "Microsoft.Web/sites",
    //   "apiVersion": "2022-03-01",
    //   "name": "[parameters('appName')]",
    //   "location": "[resourceGroup().location]",
    //   "identity": {
    //     "type": "UserAssigned",
    //     "userAssignedIdentities": {
    //       "[resourceId('Microsoft.ManagedIdentity/userAssignedIdentities', 'myIdentity')]": {}
    //     }
    //   },
    //   "properties": { ... }
    // }
    //
    // Both system-assigned AND user-assigned:
    // {
    //   "identity": {
    //     "type": "SystemAssigned, UserAssigned",
    //     "userAssignedIdentities": {
    //       "[resourceId('Microsoft.ManagedIdentity/userAssignedIdentities', 'myIdentity')]": {}
    //     }
    //   }
    // }
    //
    // =========================================================================
    // Bicep equivalent:
    //
    // resource webApp 'Microsoft.Web/sites@2022-03-01' = {
    //   name: appName
    //   location: location
    //   identity: {
    //     type: 'SystemAssigned'
    //   }
    //   properties: { ... }
    // }
    //
    // =========================================================================

    // =========================================================================
    // 6. ASP.NET CORE INTEGRATION
    // =========================================================================
    public class AspNetCoreIntegration
    {
        // --- Program.cs configuration ---
        public static void ConfigureServices()
        {
            var builder = WebApplication.CreateBuilder(args);

            // Register DefaultAzureCredential as a singleton
            builder.Services.AddSingleton(new DefaultAzureCredential());

            // Or register specific clients
            builder.Services.AddSingleton(sp =>
            {
                var credential = new DefaultAzureCredential();
                return new SecretClient(
                    new Uri(builder.Configuration["KeyVault:VaultUri"]),
                    credential);
            });

            // Use with dependency injection in controllers/services
        }
    }

    // --- Example service using managed identity ---
    public class SecretService
    {
        private readonly SecretClient _secretClient;

        public SecretService(SecretClient secretClient)
        {
            _secretClient = secretClient;
        }

        public async Task<string> GetSecretValueAsync(string secretName)
        {
            KeyVaultSecret secret = await _secretClient.GetSecretAsync(secretName);
            return secret.Value;
        }
    }

    // =========================================================================
    // 7. AZURE CLI - MANAGED IDENTITY SETUP
    // =========================================================================
    //
    // Enable system-assigned identity on App Service:
    //   az webapp identity assign --resource-group myRG --name myApp
    //   # Returns: { "principalId": "abc-123", "tenantId": "xyz-456", "type": "SystemAssigned" }
    //
    // Create user-assigned identity:
    //   az identity create --resource-group myRG --name myIdentity
    //
    // Assign user-assigned identity to App Service:
    //   az webapp identity assign --resource-group myRG --name myApp \
    //       --identities /subscriptions/<sub>/resourceGroups/myRG/providers/Microsoft.ManagedIdentity/userAssignedIdentities/myIdentity
    //
    // Grant Key Vault access (RBAC):
    //   az role assignment create \
    //       --role "Key Vault Secrets User" \
    //       --assignee <principalId> \
    //       --scope /subscriptions/<sub>/resourceGroups/myRG/providers/Microsoft.KeyVault/vaults/myVault
    //
    // Grant Key Vault access (access policy):
    //   az keyvault set-policy --name myVault \
    //       --object-id <principalId> \
    //       --secret-permissions get list
    //
    // =========================================================================
}
