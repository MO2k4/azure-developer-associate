// =============================================================================
// Shared Access Signature (SAS) Code Examples for AZ-204
// NuGet Packages Required:
//   - Azure.Storage.Blobs
//   - Azure.Identity (for user delegation SAS)
// =============================================================================

using Azure.Identity;
using Azure.Storage;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Blobs.Specialized;
using Azure.Storage.Sas;
using System;
using System.Threading.Tasks;

// =============================================================================
// 1. Account SAS -- Grants access to resources in one or more storage services
// =============================================================================

public class AccountSasExample
{
    public static string GenerateAccountSas(string accountName, string accountKey)
    {
        var sharedKeyCredential = new StorageSharedKeyCredential(accountName, accountKey);

        var sasBuilder = new AccountSasBuilder
        {
            Services = AccountSasServices.Blobs | AccountSasServices.Queues,
            ResourceTypes = AccountSasResourceTypes.Service
                          | AccountSasResourceTypes.Container
                          | AccountSasResourceTypes.Object,
            ExpiresOn = DateTimeOffset.UtcNow.AddHours(1),
            Protocol = SasProtocol.Https,                       // HTTPS only
            StartsOn = DateTimeOffset.UtcNow.AddMinutes(-5),    // Small clock skew buffer
            IPRange = new SasIPRange(
                System.Net.IPAddress.Parse("168.1.5.60"),
                System.Net.IPAddress.Parse("168.1.5.70"))       // Optional IP restriction
        };

        // Set permissions
        sasBuilder.SetPermissions(
            AccountSasPermissions.Read |
            AccountSasPermissions.Write |
            AccountSasPermissions.List);

        // Generate the SAS token
        string sasToken = sasBuilder.ToSasQueryParameters(sharedKeyCredential).ToString();

        Console.WriteLine($"Account SAS Token: ?{sasToken}");

        // Full URI example
        string blobEndpoint = $"https://{accountName}.blob.core.windows.net";
        string sasUri = $"{blobEndpoint}?{sasToken}";
        Console.WriteLine($"Account SAS URI: {sasUri}");

        return sasToken;
    }

    // Using the Account SAS to create a BlobServiceClient
    public static void UseAccountSas(string accountName, string sasToken)
    {
        string blobEndpoint = $"https://{accountName}.blob.core.windows.net";
        var serviceClient = new BlobServiceClient(new Uri($"{blobEndpoint}?{sasToken}"));

        // List containers using the SAS
        foreach (var container in serviceClient.GetBlobContainers())
        {
            Console.WriteLine($"Container: {container.Name}");
        }
    }
}

// =============================================================================
// 2. Service SAS -- Grants access to a resource in a single storage service
// =============================================================================

public class ServiceSasExample
{
    // Generate a Service SAS for a specific blob
    public static string GenerateBlobServiceSas(
        string accountName,
        string accountKey,
        string containerName,
        string blobName)
    {
        var sharedKeyCredential = new StorageSharedKeyCredential(accountName, accountKey);

        var sasBuilder = new BlobSasBuilder
        {
            BlobContainerName = containerName,
            BlobName = blobName,
            Resource = "b",                                     // "b" = blob, "c" = container
            ExpiresOn = DateTimeOffset.UtcNow.AddHours(1),
            Protocol = SasProtocol.Https,
            StartsOn = DateTimeOffset.UtcNow.AddMinutes(-5)
        };

        // Set permissions for the blob
        sasBuilder.SetPermissions(
            BlobSasPermissions.Read |
            BlobSasPermissions.Write);

        // Generate SAS token
        string sasToken = sasBuilder.ToSasQueryParameters(sharedKeyCredential).ToString();

        // Build full URI
        string blobUri = $"https://{accountName}.blob.core.windows.net/" +
                         $"{containerName}/{blobName}?{sasToken}";

        Console.WriteLine($"Service SAS URI: {blobUri}");
        return sasToken;
    }

    // Generate a Service SAS for a container (list blobs)
    public static string GenerateContainerServiceSas(
        string accountName,
        string accountKey,
        string containerName)
    {
        var sharedKeyCredential = new StorageSharedKeyCredential(accountName, accountKey);

        var sasBuilder = new BlobSasBuilder
        {
            BlobContainerName = containerName,
            Resource = "c",                                      // "c" = container
            ExpiresOn = DateTimeOffset.UtcNow.AddHours(2),
            Protocol = SasProtocol.Https
        };

        sasBuilder.SetPermissions(
            BlobContainerSasPermissions.Read |
            BlobContainerSasPermissions.List);

        string sasToken = sasBuilder.ToSasQueryParameters(sharedKeyCredential).ToString();

        string containerUri = $"https://{accountName}.blob.core.windows.net/" +
                              $"{containerName}?{sasToken}";

        Console.WriteLine($"Container SAS URI: {containerUri}");
        return sasToken;
    }

    // Using Service SAS via BlobClient
    public static async Task UseBlobServiceSasAsync(
        string accountName,
        string containerName,
        string blobName,
        string sasToken)
    {
        string blobUri = $"https://{accountName}.blob.core.windows.net/" +
                         $"{containerName}/{blobName}?{sasToken}";

        var blobClient = new BlobClient(new Uri(blobUri));

        // Download the blob
        var response = await blobClient.DownloadContentAsync();
        Console.WriteLine($"Blob content: {response.Value.Content}");
    }
}

// =============================================================================
// 3. User Delegation SAS -- MOST SECURE (uses Entra ID credentials)
// =============================================================================
// User delegation SAS is the recommended type for Blob Storage.
// It is signed with Entra ID credentials instead of the storage account key.

public class UserDelegationSasExample
{
    // Generate a User Delegation SAS for a blob
    public static async Task<string> GenerateUserDelegationSasAsync(
        string accountName,
        string containerName,
        string blobName)
    {
        // Step 1: Authenticate with Entra ID
        // The identity must have the Storage Blob Data Contributor (or similar) role
        var credential = new DefaultAzureCredential();

        string blobEndpoint = $"https://{accountName}.blob.core.windows.net";
        var blobServiceClient = new BlobServiceClient(new Uri(blobEndpoint), credential);

        // Step 2: Get a user delegation key (valid for up to 7 days)
        var delegationKey = await blobServiceClient.GetUserDelegationKeyAsync(
            DateTimeOffset.UtcNow.AddMinutes(-5),   // Start time
            DateTimeOffset.UtcNow.AddHours(1));      // Expiry time

        // Step 3: Build the SAS
        var sasBuilder = new BlobSasBuilder
        {
            BlobContainerName = containerName,
            BlobName = blobName,
            Resource = "b",
            ExpiresOn = DateTimeOffset.UtcNow.AddHours(1),
            Protocol = SasProtocol.Https,
            StartsOn = DateTimeOffset.UtcNow.AddMinutes(-5)
        };

        sasBuilder.SetPermissions(BlobSasPermissions.Read);

        // Step 4: Generate the SAS token using the user delegation key
        // Note: Uses BlobUriBuilder for cleaner URI construction
        var blobUriBuilder = new BlobUriBuilder(
            new Uri($"{blobEndpoint}/{containerName}/{blobName}"))
        {
            Sas = sasBuilder.ToSasQueryParameters(
                delegationKey.Value,
                accountName)
        };

        string fullUri = blobUriBuilder.ToUri().ToString();
        Console.WriteLine($"User Delegation SAS URI: {fullUri}");

        return fullUri;
    }

    // Revoke all user delegation SAS tokens
    public static async Task RevokeUserDelegationKeysAsync(string accountName)
    {
        var credential = new DefaultAzureCredential();
        string blobEndpoint = $"https://{accountName}.blob.core.windows.net";
        var blobServiceClient = new BlobServiceClient(new Uri(blobEndpoint), credential);

        // This revokes ALL user delegation keys, invalidating all user delegation SAS tokens
        // created with those keys
        // Note: There is no selective revocation -- all keys are revoked together
        // In the current SDK, you would use the REST API or Azure CLI:
        // az storage account revoke-delegation-keys --name <account>
        Console.WriteLine("To revoke user delegation keys, use:");
        Console.WriteLine($"  az storage account revoke-delegation-keys --name {accountName}");
    }
}

// =============================================================================
// 4. Stored Access Policies -- Enable SAS revocation for Service SAS
// =============================================================================
// A stored access policy gives additional control over service SAS tokens.
// Maximum 5 stored access policies per container/queue/table/share.

public class StoredAccessPolicyExample
{
    // Create a stored access policy on a blob container
    public static async Task CreateStoredAccessPolicyAsync(
        string connectionString,
        string containerName)
    {
        var blobServiceClient = new BlobServiceClient(connectionString);
        var containerClient = blobServiceClient.GetBlobContainerClient(containerName);

        // Ensure container exists
        await containerClient.CreateIfNotExistsAsync();

        // Define the stored access policy
        var permissions = new List<BlobSignedIdentifier>
        {
            new BlobSignedIdentifier
            {
                Id = "readpolicy",  // Policy identifier (up to 64 chars)
                AccessPolicy = new BlobAccessPolicy
                {
                    // Omit StartOn to make it effective immediately
                    ExpiresOn = DateTimeOffset.UtcNow.AddDays(30),
                    Permissions = "rl"  // r = read, l = list
                }
            },
            new BlobSignedIdentifier
            {
                Id = "writepolicy",
                AccessPolicy = new BlobAccessPolicy
                {
                    ExpiresOn = DateTimeOffset.UtcNow.AddDays(7),
                    Permissions = "rwl"  // r = read, w = write, l = list
                }
            }
        };

        // Set the access policies on the container
        await containerClient.SetAccessPolicyAsync(permissions: permissions);
        Console.WriteLine("Stored access policies created successfully.");
    }

    // Generate a Service SAS associated with a stored access policy
    public static string GenerateSasWithStoredPolicy(
        string accountName,
        string accountKey,
        string containerName,
        string blobName,
        string policyId)
    {
        var sharedKeyCredential = new StorageSharedKeyCredential(accountName, accountKey);

        var sasBuilder = new BlobSasBuilder
        {
            BlobContainerName = containerName,
            BlobName = blobName,
            Resource = "b",
            Identifier = policyId  // Reference the stored access policy
            // Note: Do NOT set ExpiresOn or Permissions here --
            // they come from the stored access policy.
            // Setting them here would override the policy values.
        };

        string sasToken = sasBuilder.ToSasQueryParameters(sharedKeyCredential).ToString();

        string blobUri = $"https://{accountName}.blob.core.windows.net/" +
                         $"{containerName}/{blobName}?{sasToken}";

        Console.WriteLine($"SAS with stored policy: {blobUri}");
        return sasToken;
    }

    // Revoke a stored access policy (invalidates all SAS tokens using it)
    public static async Task RevokeStoredAccessPolicyAsync(
        string connectionString,
        string containerName,
        string policyIdToRevoke)
    {
        var blobServiceClient = new BlobServiceClient(connectionString);
        var containerClient = blobServiceClient.GetBlobContainerClient(containerName);

        // Get current policies
        var properties = await containerClient.GetAccessPolicyAsync();
        var currentPolicies = new List<BlobSignedIdentifier>(properties.Value.SignedIdentifiers);

        // Remove the policy to revoke
        currentPolicies.RemoveAll(p => p.Id == policyIdToRevoke);

        // Update the container with the remaining policies
        await containerClient.SetAccessPolicyAsync(permissions: currentPolicies);
        Console.WriteLine($"Stored access policy '{policyIdToRevoke}' has been revoked.");
    }

    // Modify a stored access policy (also invalidates existing SAS tokens)
    public static async Task ModifyStoredAccessPolicyAsync(
        string connectionString,
        string containerName,
        string policyIdToModify)
    {
        var blobServiceClient = new BlobServiceClient(connectionString);
        var containerClient = blobServiceClient.GetBlobContainerClient(containerName);

        var properties = await containerClient.GetAccessPolicyAsync();
        var policies = new List<BlobSignedIdentifier>(properties.Value.SignedIdentifiers);

        // Find and modify the policy
        var policy = policies.Find(p => p.Id == policyIdToModify);
        if (policy != null)
        {
            // Change expiry to make it expire sooner
            policy.AccessPolicy.ExpiresOn = DateTimeOffset.UtcNow.AddMinutes(5);
            // Or change permissions
            policy.AccessPolicy.Permissions = "r"; // Read only

            await containerClient.SetAccessPolicyAsync(permissions: policies);
            Console.WriteLine($"Stored access policy '{policyIdToModify}' has been modified.");
        }
    }
}

// =============================================================================
// 5. Using SAS Tokens to Access Resources
// =============================================================================

public class SasUsageExamples
{
    // Upload a blob using a SAS URI
    public static async Task UploadWithSasAsync(string sasUri, string content)
    {
        var blobClient = new BlobClient(new Uri(sasUri));

        using var stream = new System.IO.MemoryStream(
            System.Text.Encoding.UTF8.GetBytes(content));

        await blobClient.UploadAsync(stream, overwrite: true);
        Console.WriteLine("Blob uploaded successfully using SAS.");
    }

    // Download a blob using a SAS URI
    public static async Task<string> DownloadWithSasAsync(string sasUri)
    {
        var blobClient = new BlobClient(new Uri(sasUri));

        var response = await blobClient.DownloadContentAsync();
        string content = response.Value.Content.ToString();
        Console.WriteLine($"Downloaded: {content}");
        return content;
    }

    // List blobs in a container using a SAS URI
    public static async Task ListBlobsWithSasAsync(string containerSasUri)
    {
        var containerClient = new BlobContainerClient(new Uri(containerSasUri));

        await foreach (var blobItem in containerClient.GetBlobsAsync())
        {
            Console.WriteLine($"  Blob: {blobItem.Name} " +
                $"(Size: {blobItem.Properties.ContentLength} bytes, " +
                $"Type: {blobItem.Properties.BlobType})");
        }
    }

    // Generate SAS on-the-fly from a BlobClient (convenience method)
    public static Uri GenerateSasFromBlobClient(
        string connectionString,
        string containerName,
        string blobName)
    {
        var blobClient = new BlobClient(connectionString, containerName, blobName);

        // Check if the client can generate a SAS (needs shared key credential)
        if (blobClient.CanGenerateSasUri)
        {
            var sasBuilder = new BlobSasBuilder
            {
                BlobContainerName = containerName,
                BlobName = blobName,
                Resource = "b",
                ExpiresOn = DateTimeOffset.UtcNow.AddHours(1)
            };
            sasBuilder.SetPermissions(BlobSasPermissions.Read);

            Uri sasUri = blobClient.GenerateSasUri(sasBuilder);
            Console.WriteLine($"Generated SAS URI: {sasUri}");
            return sasUri;
        }
        else
        {
            Console.WriteLine("BlobClient cannot generate SAS (not using shared key).");
            throw new InvalidOperationException("Cannot generate SAS URI.");
        }
    }
}

// =============================================================================
// 6. Complete End-to-End Example
// =============================================================================

public class EndToEndSasExample
{
    public static async Task RunAsync()
    {
        string accountName = "mystorageaccount";
        string containerName = "mycontainer";
        string blobName = "sample.txt";

        // ---- Option A: User Delegation SAS (most secure, recommended) ----
        Console.WriteLine("=== User Delegation SAS ===");
        string userDelegationSasUri = await UserDelegationSasExample
            .GenerateUserDelegationSasAsync(accountName, containerName, blobName);

        // Use it to download
        await SasUsageExamples.DownloadWithSasAsync(userDelegationSasUri);

        // ---- Option B: Service SAS with Stored Access Policy ----
        Console.WriteLine("\n=== Service SAS with Stored Access Policy ===");
        string connectionString = "DefaultEndpointsProtocol=https;AccountName=...";
        string accountKey = "YOUR_ACCOUNT_KEY";

        // Create the policy first
        await StoredAccessPolicyExample.CreateStoredAccessPolicyAsync(
            connectionString, containerName);

        // Generate SAS referencing the policy
        string policyBasedSas = StoredAccessPolicyExample.GenerateSasWithStoredPolicy(
            accountName, accountKey, containerName, blobName, "readpolicy");

        // ---- Option C: Ad-hoc Service SAS ----
        Console.WriteLine("\n=== Ad-hoc Service SAS ===");
        string serviceSas = ServiceSasExample.GenerateBlobServiceSas(
            accountName, accountKey, containerName, blobName);
    }
}
