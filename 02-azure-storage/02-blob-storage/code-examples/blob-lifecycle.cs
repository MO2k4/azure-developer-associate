// =============================================================================
// AZ-204: Azure Blob Storage - Lifecycle, Tiers, Leases, and SAS Tokens
// NuGet Packages Required:
//   Azure.Storage.Blobs
//   Azure.Identity
//   Azure.ResourceManager.Storage  (for lifecycle management)
// =============================================================================

using Azure;
using Azure.Identity;
using Azure.Storage;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Blobs.Specialized;
using Azure.Storage.Sas;

// =============================================================================
// 1. LIFECYCLE MANAGEMENT POLICIES (Programmatic)
// =============================================================================

// Note: Lifecycle policies are typically set via Azure Portal, CLI, or ARM/Bicep.
// The Azure.ResourceManager.Storage SDK can manage them programmatically.
// Below shows the CLI approach and the REST/JSON structure.

// --- CLI: Set lifecycle policy from JSON file ---
// az storage account management-policy create \
//     --account-name mystorageaccount \
//     --resource-group myresourcegroup \
//     --policy @lifecycle-policy.json

// --- CLI: Get current policy ---
// az storage account management-policy show \
//     --account-name mystorageaccount \
//     --resource-group myresourcegroup

// --- CLI: Delete policy ---
// az storage account management-policy delete \
//     --account-name mystorageaccount \
//     --resource-group myresourcegroup

// --- Example lifecycle policy JSON ---
/*
{
  "rules": [
    {
      "enabled": true,
      "name": "move-to-cool-after-30-days",
      "type": "Lifecycle",
      "definition": {
        "actions": {
          "baseBlob": {
            "tierToCool": {
              "daysAfterModificationGreaterThan": 30
            }
          }
        },
        "filters": {
          "blobTypes": ["blockBlob"],
          "prefixMatch": ["logs/", "data/archive/"]
        }
      }
    },
    {
      "enabled": true,
      "name": "archive-and-delete-old-data",
      "type": "Lifecycle",
      "definition": {
        "actions": {
          "baseBlob": {
            "tierToCool": {
              "daysAfterModificationGreaterThan": 30
            },
            "tierToArchive": {
              "daysAfterModificationGreaterThan": 90
            },
            "delete": {
              "daysAfterModificationGreaterThan": 365
            }
          },
          "snapshot": {
            "delete": {
              "daysAfterCreationGreaterThan": 90
            }
          },
          "version": {
            "delete": {
              "daysAfterCreationGreaterThan": 90
            }
          }
        },
        "filters": {
          "blobTypes": ["blockBlob"]
        }
      }
    },
    {
      "enabled": true,
      "name": "delete-old-logs",
      "type": "Lifecycle",
      "definition": {
        "actions": {
          "baseBlob": {
            "delete": {
              "daysAfterModificationGreaterThan": 60
            }
          }
        },
        "filters": {
          "blobTypes": ["appendBlob"],
          "prefixMatch": ["logs/"]
        }
      }
    },
    {
      "enabled": true,
      "name": "auto-tier-tagged-blobs",
      "type": "Lifecycle",
      "definition": {
        "actions": {
          "baseBlob": {
            "tierToArchive": {
              "daysAfterModificationGreaterThan": 90
            }
          }
        },
        "filters": {
          "blobTypes": ["blockBlob"],
          "blobIndexMatch": [
            {
              "name": "DataClass",
              "op": "==",
              "value": "Archivable"
            }
          ]
        }
      }
    }
  ]
}
*/


// =============================================================================
// 2. WORKING WITH ACCESS TIERS
// =============================================================================

string connectionString = "DefaultEndpointsProtocol=https;AccountName=mystorageaccount;AccountKey=...;EndpointSuffix=core.windows.net";
BlobServiceClient serviceClient = new BlobServiceClient(connectionString);
BlobContainerClient containerClient = serviceClient.GetBlobContainerClient("my-container");
BlobClient blobClient = containerClient.GetBlobClient("data.txt");

// --- Set access tier on upload ---
var uploadOptions = new BlobUploadOptions
{
    AccessTier = AccessTier.Cool
};
await blobClient.UploadAsync(BinaryData.FromString("Cool tier data"), uploadOptions);

// --- Change access tier of an existing blob ---
await blobClient.SetAccessTierAsync(AccessTier.Hot);

// --- Move to Archive ---
await blobClient.SetAccessTierAsync(AccessTier.Archive);

// --- Rehydrate from Archive ---
// Option 1: Change tier in-place (can take up to 15 hours)
await blobClient.SetAccessTierAsync(
    AccessTier.Hot,
    rehydratePriority: RehydratePriority.High);  // High = < 1 hour for < 10 GB

// Option 2: Copy to a new blob in an online tier (preferred)
BlobClient rehydratedBlob = containerClient.GetBlobClient("data-rehydrated.txt");
var copyOptions = new BlobCopyFromUriOptions
{
    AccessTier = AccessTier.Hot,
    RehydratePriority = RehydratePriority.Standard  // Standard = up to 15 hours
};
CopyFromUriOperation copyOp = await rehydratedBlob.StartCopyFromUriAsync(
    blobClient.Uri, copyOptions);

// --- Check rehydration status ---
BlobProperties props = await blobClient.GetPropertiesAsync();
if (props.ArchiveStatus != null)
{
    Console.WriteLine($"Rehydration in progress: {props.ArchiveStatus}");
    // Values: rehydrate-pending-to-hot, rehydrate-pending-to-cool
}

// --- Set default access tier for the storage account (via CLI) ---
// az storage account update \
//     --name mystorageaccount \
//     --resource-group myresourcegroup \
//     --access-tier Cool


// =============================================================================
// 3. LEASE OPERATIONS (Pessimistic Concurrency)
// =============================================================================

BlobClient leaseBlob = containerClient.GetBlobClient("important-file.txt");

// Ensure the blob exists
await leaseBlob.UploadAsync(BinaryData.FromString("Critical data"), overwrite: true);

// --- Acquire a lease ---
BlobLeaseClient leaseClient = leaseBlob.GetBlobLeaseClient();

// Finite lease: 15 to 60 seconds
BlobLease lease = await leaseClient.AcquireAsync(TimeSpan.FromSeconds(30));
Console.WriteLine($"Lease ID: {lease.LeaseId}");

// Infinite lease: never expires, must be explicitly released
// BlobLease infiniteLease = await leaseClient.AcquireAsync(TimeSpan.FromSeconds(-1));

// --- Write to blob with lease (must include lease ID) ---
var conditions = new BlobRequestConditions
{
    LeaseId = lease.LeaseId
};
await leaseBlob.UploadAsync(
    BinaryData.FromString("Updated critical data"),
    new BlobUploadOptions
    {
        Conditions = conditions
    });

// --- Renew the lease (before it expires) ---
await leaseClient.RenewAsync();

// --- Release the lease (immediately available to others) ---
await leaseClient.ReleaseAsync();

// --- Break the lease (force break, with optional break period) ---
// Break allows a grace period; others can acquire after break period expires
BlobLeaseClient breakLeaseClient = leaseBlob.GetBlobLeaseClient();
// First acquire a new lease
BlobLease newLease = await breakLeaseClient.AcquireAsync(TimeSpan.FromSeconds(60));
// Then break it with a 15-second grace period
await breakLeaseClient.BreakAsync(TimeSpan.FromSeconds(15));

// --- Change the lease ID ---
BlobLeaseClient changeLeaseClient = leaseBlob.GetBlobLeaseClient();
BlobLease changeLease = await changeLeaseClient.AcquireAsync(TimeSpan.FromSeconds(30));
string newLeaseId = Guid.NewGuid().ToString();
await changeLeaseClient.ChangeAsync(newLeaseId);

// Release the changed lease
BlobLeaseClient releaseClient = leaseBlob.GetBlobLeaseClient(newLeaseId);
await releaseClient.ReleaseAsync();

// --- Container Lease (prevents container deletion) ---
BlobLeaseClient containerLeaseClient = containerClient.GetBlobLeaseClient();
BlobLease containerLease = await containerLeaseClient.AcquireAsync(TimeSpan.FromSeconds(30));
Console.WriteLine($"Container Lease ID: {containerLease.LeaseId}");
await containerLeaseClient.ReleaseAsync();

// --- Check lease status on a blob ---
BlobProperties leaseProps = await leaseBlob.GetPropertiesAsync();
Console.WriteLine($"Lease Status: {leaseProps.LeaseStatus}");    // Locked / Unlocked
Console.WriteLine($"Lease State: {leaseProps.LeaseState}");      // Available / Leased / Breaking / Broken / Expired
Console.WriteLine($"Lease Duration: {leaseProps.LeaseDuration}"); // Infinite / Fixed


// =============================================================================
// 4. SAS TOKEN GENERATION
// =============================================================================

string accountName = "mystorageaccount";
string accountKey = "your-account-key-here";
StorageSharedKeyCredential sharedKeyCredential = new StorageSharedKeyCredential(
    accountName, accountKey);

// --- 4a. ACCOUNT SAS ---
// Grants access to resources across one or more storage services
AccountSasBuilder accountSasBuilder = new AccountSasBuilder()
{
    Services = AccountSasServices.Blobs | AccountSasServices.Queues,
    ResourceTypes = AccountSasResourceTypes.Container | AccountSasResourceTypes.Object,
    ExpiresOn = DateTimeOffset.UtcNow.AddHours(1),
    Protocol = SasProtocol.HttpsOnly
};
accountSasBuilder.SetPermissions(
    AccountSasPermissions.Read |
    AccountSasPermissions.Write |
    AccountSasPermissions.List);

// Optional: restrict to IP range
// accountSasBuilder.IPRange = new SasIPRange(IPAddress.Parse("168.1.5.60"), IPAddress.Parse("168.1.5.70"));

string accountSasToken = accountSasBuilder.ToSasQueryParameters(sharedKeyCredential).ToString();
Console.WriteLine($"Account SAS Token: ?{accountSasToken}");

// Use the account SAS
Uri accountSasUri = new Uri($"https://{accountName}.blob.core.windows.net?{accountSasToken}");
BlobServiceClient sasServiceClient = new BlobServiceClient(accountSasUri);


// --- 4b. SERVICE SAS ---
// Grants access to resources in a single service (e.g., Blob)
BlobSasBuilder serviceSasBuilder = new BlobSasBuilder()
{
    BlobContainerName = "my-container",
    BlobName = "my-blob.txt",        // Omit for container-level SAS
    Resource = "b",                   // "b" = blob, "c" = container
    ExpiresOn = DateTimeOffset.UtcNow.AddHours(1),
    Protocol = SasProtocol.HttpsOnly
};
serviceSasBuilder.SetPermissions(BlobSasPermissions.Read | BlobSasPermissions.Write);

string serviceSasToken = serviceSasBuilder.ToSasQueryParameters(sharedKeyCredential).ToString();
Console.WriteLine($"Service SAS Token: ?{serviceSasToken}");

// Use the service SAS
Uri blobSasUri = new Uri($"https://{accountName}.blob.core.windows.net/my-container/my-blob.txt?{serviceSasToken}");
BlobClient sasBlobClient = new BlobClient(blobSasUri);


// --- 4c. SERVICE SAS WITH STORED ACCESS POLICY ---
// Reference a stored access policy instead of inline permissions
BlobSasBuilder policySasBuilder = new BlobSasBuilder()
{
    BlobContainerName = "my-container",
    Resource = "c",
    Identifier = "my-stored-policy"   // Name of the stored access policy
    // Do NOT set ExpiresOn or Permissions - they come from the policy
};

string policySasToken = policySasBuilder.ToSasQueryParameters(sharedKeyCredential).ToString();

// Create a stored access policy on a container
BlobSignedIdentifier identifier = new BlobSignedIdentifier
{
    Id = "my-stored-policy",
    AccessPolicy = new BlobAccessPolicy
    {
        PolicyStartsOn = DateTimeOffset.UtcNow,
        PolicyExpiresOn = DateTimeOffset.UtcNow.AddDays(7),
        Permissions = "rl"  // r = read, l = list
    }
};
await containerClient.SetAccessPolicyAsync(permissions: new[] { identifier });


// --- 4d. USER DELEGATION SAS (Most Secure - uses Entra ID) ---
// Step 1: Authenticate with Entra ID
BlobServiceClient entraServiceClient = new BlobServiceClient(
    new Uri($"https://{accountName}.blob.core.windows.net"),
    new DefaultAzureCredential());

// Step 2: Get user delegation key (valid for up to 7 days)
UserDelegationKey delegationKey = await entraServiceClient.GetUserDelegationKeyAsync(
    DateTimeOffset.UtcNow,
    DateTimeOffset.UtcNow.AddDays(1));

// Step 3: Build the SAS
BlobSasBuilder userDelegationSasBuilder = new BlobSasBuilder()
{
    BlobContainerName = "my-container",
    BlobName = "secure-blob.txt",
    Resource = "b",
    StartsOn = DateTimeOffset.UtcNow,
    ExpiresOn = DateTimeOffset.UtcNow.AddHours(1),
    Protocol = SasProtocol.HttpsOnly
};
userDelegationSasBuilder.SetPermissions(BlobSasPermissions.Read);

// Step 4: Generate the token using the delegation key (NOT account key)
string userDelegationSasToken = userDelegationSasBuilder
    .ToSasQueryParameters(delegationKey, accountName)
    .ToString();

Console.WriteLine($"User Delegation SAS Token: ?{userDelegationSasToken}");

// Use the user delegation SAS
Uri userDelegationUri = new Uri(
    $"https://{accountName}.blob.core.windows.net/my-container/secure-blob.txt?{userDelegationSasToken}");
BlobClient udSasBlobClient = new BlobClient(userDelegationUri);

// --- Revoke all user delegation SAS tokens ---
// This revokes the delegation key, which invalidates ALL user delegation SAS tokens
// created with that key
// az storage account revoke-delegation-keys \
//     --name mystorageaccount \
//     --resource-group myresourcegroup


// =============================================================================
// 5. STORED ACCESS POLICIES (Full Example)
// =============================================================================

// --- Create multiple stored access policies (max 5 per container) ---
List<BlobSignedIdentifier> policies = new List<BlobSignedIdentifier>
{
    new BlobSignedIdentifier
    {
        Id = "read-only-policy",
        AccessPolicy = new BlobAccessPolicy
        {
            PolicyStartsOn = DateTimeOffset.UtcNow,
            PolicyExpiresOn = DateTimeOffset.UtcNow.AddDays(30),
            Permissions = "r"
        }
    },
    new BlobSignedIdentifier
    {
        Id = "read-write-policy",
        AccessPolicy = new BlobAccessPolicy
        {
            PolicyStartsOn = DateTimeOffset.UtcNow,
            PolicyExpiresOn = DateTimeOffset.UtcNow.AddDays(7),
            Permissions = "rw"
        }
    },
    new BlobSignedIdentifier
    {
        Id = "full-access-policy",
        AccessPolicy = new BlobAccessPolicy
        {
            PolicyStartsOn = DateTimeOffset.UtcNow,
            PolicyExpiresOn = DateTimeOffset.UtcNow.AddDays(1),
            Permissions = "racwdl"  // read, add, create, write, delete, list
        }
    }
};

await containerClient.SetAccessPolicyAsync(permissions: policies);

// --- Revoke a stored access policy (delete it) ---
// Remove the policy from the list and re-set
policies.RemoveAll(p => p.Id == "full-access-policy");
await containerClient.SetAccessPolicyAsync(permissions: policies);
// Any SAS tokens referencing "full-access-policy" are now invalid

// --- Modify a policy (change expiry or permissions) ---
var readPolicy = policies.First(p => p.Id == "read-only-policy");
readPolicy.AccessPolicy.PolicyExpiresOn = DateTimeOffset.UtcNow.AddDays(60);
await containerClient.SetAccessPolicyAsync(permissions: policies);
// All existing SAS tokens referencing this policy now use the updated constraints
