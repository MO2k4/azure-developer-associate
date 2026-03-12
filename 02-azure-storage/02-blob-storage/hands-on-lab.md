# Azure Blob Storage - Hands-On Labs

## Prerequisites

- Azure subscription (free tier works)
- Azure CLI installed (`az --version`)
- .NET 6+ SDK installed (`dotnet --version`)
- A text editor or IDE

### Initial Setup

```bash
# Login to Azure
az login

# Set variables (used throughout all labs)
RESOURCE_GROUP="rg-az204-bloblab"
LOCATION="eastus"
STORAGE_ACCOUNT="staz204blob$RANDOM"
CONTAINER_NAME="lab-container"

# Create resource group
az group create --name $RESOURCE_GROUP --location $LOCATION

# Create storage account (Standard GPv2, LRS)
az storage account create \
    --name $STORAGE_ACCOUNT \
    --resource-group $RESOURCE_GROUP \
    --location $LOCATION \
    --sku Standard_LRS \
    --kind StorageV2 \
    --access-tier Hot

# Get connection string
CONNECTION_STRING=$(az storage account show-connection-string \
    --name $STORAGE_ACCOUNT \
    --resource-group $RESOURCE_GROUP \
    --query connectionString -o tsv)

echo "Storage Account: $STORAGE_ACCOUNT"
echo "Connection String: $CONNECTION_STRING"
```

---

## Lab 1: Create Storage Account, Upload Blobs, Manage Metadata

### Objective
Learn to create containers, upload blobs, and work with properties and metadata using both CLI and C# SDK.

### Part A: CLI Operations

```bash
# Step 1: Create a container
az storage container create \
    --name $CONTAINER_NAME \
    --connection-string "$CONNECTION_STRING"

# Step 2: Create sample files locally
echo "This is a sample text file for AZ-204 lab." > /tmp/sample.txt
echo '{"name": "AZ-204", "topic": "Blob Storage"}' > /tmp/data.json
echo "<html><body><h1>Hello Blob Storage</h1></body></html>" > /tmp/index.html

# Step 3: Upload blobs
az storage blob upload \
    --container-name $CONTAINER_NAME \
    --name "documents/sample.txt" \
    --file /tmp/sample.txt \
    --connection-string "$CONNECTION_STRING"

az storage blob upload \
    --container-name $CONTAINER_NAME \
    --name "data/data.json" \
    --file /tmp/data.json \
    --content-type "application/json" \
    --connection-string "$CONNECTION_STRING"

az storage blob upload \
    --container-name $CONTAINER_NAME \
    --name "web/index.html" \
    --file /tmp/index.html \
    --content-type "text/html" \
    --connection-string "$CONNECTION_STRING"

# Step 4: List blobs
az storage blob list \
    --container-name $CONTAINER_NAME \
    --connection-string "$CONNECTION_STRING" \
    --output table

# Step 5: List blobs with a prefix
az storage blob list \
    --container-name $CONTAINER_NAME \
    --prefix "documents/" \
    --connection-string "$CONNECTION_STRING" \
    --output table

# Step 6: Set metadata on a blob
az storage blob metadata update \
    --container-name $CONTAINER_NAME \
    --name "documents/sample.txt" \
    --metadata Author=LabUser Department=Engineering Project=AZ204 \
    --connection-string "$CONNECTION_STRING"

# Step 7: Get metadata
az storage blob metadata show \
    --container-name $CONTAINER_NAME \
    --name "documents/sample.txt" \
    --connection-string "$CONNECTION_STRING"

# Step 8: Get blob properties
az storage blob show \
    --container-name $CONTAINER_NAME \
    --name "documents/sample.txt" \
    --connection-string "$CONNECTION_STRING"

# Step 9: Set blob content type (system property)
az storage blob update \
    --container-name $CONTAINER_NAME \
    --name "documents/sample.txt" \
    --content-type "text/plain; charset=utf-8" \
    --connection-string "$CONNECTION_STRING"

# Step 10: Download a blob
az storage blob download \
    --container-name $CONTAINER_NAME \
    --name "documents/sample.txt" \
    --file /tmp/downloaded-sample.txt \
    --connection-string "$CONNECTION_STRING"

cat /tmp/downloaded-sample.txt
```

### Part B: C# SDK Operations

```bash
# Create a new console project
mkdir -p /tmp/az204-blob-lab1 && cd /tmp/az204-blob-lab1
dotnet new console
dotnet add package Azure.Storage.Blobs
dotnet add package Azure.Identity
```

Replace the contents of `Program.cs`:

```csharp
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

// Replace with your connection string
string connectionString = Environment.GetEnvironmentVariable("AZURE_STORAGE_CONNECTION_STRING")
    ?? "YOUR_CONNECTION_STRING_HERE";

string containerName = "lab-sdk-container";

// Create service client
BlobServiceClient serviceClient = new BlobServiceClient(connectionString);

// === Step 1: Create container ===
Console.WriteLine("--- Creating container ---");
BlobContainerClient containerClient = await serviceClient.CreateBlobContainerAsync(
    containerName, PublicAccessType.None);
Console.WriteLine($"Container '{containerName}' created.");

// === Step 2: Upload blobs ===
Console.WriteLine("\n--- Uploading blobs ---");

// Upload text content
BlobClient textBlob = containerClient.GetBlobClient("notes/study-notes.txt");
await textBlob.UploadAsync(
    BinaryData.FromString("AZ-204 Blob Storage study notes."),
    overwrite: true);
Console.WriteLine($"Uploaded: {textBlob.Name}");

// Upload with options (content type + metadata)
BlobClient jsonBlob = containerClient.GetBlobClient("data/config.json");
var uploadOptions = new BlobUploadOptions
{
    HttpHeaders = new BlobHttpHeaders { ContentType = "application/json" },
    Metadata = new Dictionary<string, string>
    {
        { "Environment", "Development" },
        { "Version", "1" }
    }
};
await jsonBlob.UploadAsync(
    BinaryData.FromString("{\"setting\": \"value\"}"),
    uploadOptions);
Console.WriteLine($"Uploaded: {jsonBlob.Name} with metadata and content type");

// === Step 3: List blobs ===
Console.WriteLine("\n--- Listing all blobs ---");
await foreach (BlobItem blob in containerClient.GetBlobsAsync())
{
    Console.WriteLine($"  Blob: {blob.Name} | Size: {blob.Properties.ContentLength} bytes");
}

// === Step 4: Get and display properties ===
Console.WriteLine("\n--- Blob properties ---");
BlobProperties props = await jsonBlob.GetPropertiesAsync();
Console.WriteLine($"  Content Type: {props.ContentType}");
Console.WriteLine($"  Content Length: {props.ContentLength}");
Console.WriteLine($"  Last Modified: {props.LastModified}");
Console.WriteLine($"  ETag: {props.ETag}");
Console.WriteLine($"  Access Tier: {props.AccessTier}");

// === Step 5: Get metadata ===
Console.WriteLine("\n--- Blob metadata ---");
foreach (var kvp in props.Metadata)
{
    Console.WriteLine($"  {kvp.Key} = {kvp.Value}");
}

// === Step 6: Update metadata (replaces all existing) ===
Console.WriteLine("\n--- Updating metadata ---");
await jsonBlob.SetMetadataAsync(new Dictionary<string, string>
{
    { "Environment", "Production" },
    { "Version", "2" },
    { "UpdatedBy", "LabScript" }
});

BlobProperties updatedProps = await jsonBlob.GetPropertiesAsync();
Console.WriteLine("Updated metadata:");
foreach (var kvp in updatedProps.Metadata)
{
    Console.WriteLine($"  {kvp.Key} = {kvp.Value}");
}

// === Step 7: Download blob ===
Console.WriteLine("\n--- Downloading blob ---");
BlobDownloadResult download = await textBlob.DownloadContentAsync();
Console.WriteLine($"Downloaded content: {download.Content}");

// === Step 8: Copy blob ===
Console.WriteLine("\n--- Copying blob ---");
BlobClient copyBlob = containerClient.GetBlobClient("notes/study-notes-backup.txt");
CopyFromUriOperation copyOp = await copyBlob.StartCopyFromUriAsync(textBlob.Uri);
await copyOp.WaitForCompletionAsync();
Console.WriteLine($"Copied to: {copyBlob.Name}");

// === Step 9: List with pagination ===
Console.WriteLine("\n--- Listing with pagination (page size = 2) ---");
int pageNum = 0;
await foreach (var page in containerClient.GetBlobsAsync().AsPages(pageSizeHint: 2))
{
    pageNum++;
    Console.WriteLine($"  Page {pageNum}:");
    foreach (BlobItem blob in page.Values)
    {
        Console.WriteLine($"    {blob.Name}");
    }
}

// === Step 10: Delete a blob ===
Console.WriteLine("\n--- Deleting blob ---");
await textBlob.DeleteIfExistsAsync();
Console.WriteLine($"Deleted: notes/study-notes.txt");

// === Cleanup ===
Console.WriteLine("\n--- Cleanup: deleting container ---");
await containerClient.DeleteIfExistsAsync();
Console.WriteLine($"Container '{containerName}' deleted.");
```

```bash
# Run the lab
export AZURE_STORAGE_CONNECTION_STRING="$CONNECTION_STRING"
cd /tmp/az204-blob-lab1
dotnet run
```

### What You Learned
- Creating BlobServiceClient, BlobContainerClient, BlobClient
- Uploading blobs with and without options (content type, metadata)
- Listing blobs with and without pagination
- Getting and setting properties and metadata
- Copying and deleting blobs

---

## Lab 2: Implement Lifecycle Management Policies

### Objective
Create and manage lifecycle management policies using the Azure CLI and JSON.

### Step 1: Create the Lifecycle Policy JSON

```bash
cat > /tmp/lifecycle-policy.json << 'EOF'
{
  "rules": [
    {
      "enabled": true,
      "name": "move-logs-to-cool",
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
          "prefixMatch": ["logs/"]
        }
      }
    },
    {
      "enabled": true,
      "name": "archive-old-data",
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
          }
        },
        "filters": {
          "blobTypes": ["blockBlob"],
          "prefixMatch": ["data/archive/"]
        }
      }
    },
    {
      "enabled": true,
      "name": "cleanup-temp-files",
      "type": "Lifecycle",
      "definition": {
        "actions": {
          "baseBlob": {
            "delete": {
              "daysAfterModificationGreaterThan": 7
            }
          }
        },
        "filters": {
          "blobTypes": ["blockBlob"],
          "prefixMatch": ["temp/", "tmp/"]
        }
      }
    }
  ]
}
EOF
```

### Step 2: Apply the Policy

```bash
# Apply the lifecycle policy to the storage account
az storage account management-policy create \
    --account-name $STORAGE_ACCOUNT \
    --resource-group $RESOURCE_GROUP \
    --policy @/tmp/lifecycle-policy.json
```

### Step 3: Verify the Policy

```bash
# View the current policy
az storage account management-policy show \
    --account-name $STORAGE_ACCOUNT \
    --resource-group $RESOURCE_GROUP
```

### Step 4: Upload Test Blobs to See Which Rules Apply

```bash
# Upload blobs that match different rules
echo "Log entry 1" > /tmp/log1.txt
echo "Archive data" > /tmp/archive1.txt
echo "Temp file" > /tmp/temp1.txt

az storage blob upload --container-name $CONTAINER_NAME --name "logs/app-2024-01.log" \
    --file /tmp/log1.txt --connection-string "$CONNECTION_STRING"

az storage blob upload --container-name $CONTAINER_NAME --name "data/archive/report-q1.csv" \
    --file /tmp/archive1.txt --connection-string "$CONNECTION_STRING"

az storage blob upload --container-name $CONTAINER_NAME --name "temp/scratch.txt" \
    --file /tmp/temp1.txt --connection-string "$CONNECTION_STRING"

echo "Blobs uploaded. Lifecycle rules will apply based on daysAfterModification thresholds."
echo "Note: Lifecycle policies run once per day and may take up to 24 hours to take effect."
```

### Step 5: Manually Set Access Tiers (To Simulate Lifecycle Actions)

```bash
# Change a blob to Cool tier
az storage blob set-tier \
    --container-name $CONTAINER_NAME \
    --name "logs/app-2024-01.log" \
    --tier Cool \
    --connection-string "$CONNECTION_STRING"

# Change a blob to Archive tier
az storage blob set-tier \
    --container-name $CONTAINER_NAME \
    --name "data/archive/report-q1.csv" \
    --tier Archive \
    --connection-string "$CONNECTION_STRING"

# Verify tier changes
az storage blob show \
    --container-name $CONTAINER_NAME \
    --name "logs/app-2024-01.log" \
    --connection-string "$CONNECTION_STRING" \
    --query "properties.blobTier" -o tsv

az storage blob show \
    --container-name $CONTAINER_NAME \
    --name "data/archive/report-q1.csv" \
    --connection-string "$CONNECTION_STRING" \
    --query "properties.blobTier" -o tsv
```

### Step 6: Modify the Policy

```bash
# Update policy -- add a new rule for Cold tier
cat > /tmp/lifecycle-policy-v2.json << 'EOF'
{
  "rules": [
    {
      "enabled": true,
      "name": "tiered-data-management",
      "type": "Lifecycle",
      "definition": {
        "actions": {
          "baseBlob": {
            "tierToCool": {
              "daysAfterModificationGreaterThan": 30
            },
            "tierToCold": {
              "daysAfterModificationGreaterThan": 60
            },
            "tierToArchive": {
              "daysAfterModificationGreaterThan": 120
            },
            "delete": {
              "daysAfterModificationGreaterThan": 365
            }
          }
        },
        "filters": {
          "blobTypes": ["blockBlob"]
        }
      }
    }
  ]
}
EOF

az storage account management-policy create \
    --account-name $STORAGE_ACCOUNT \
    --resource-group $RESOURCE_GROUP \
    --policy @/tmp/lifecycle-policy-v2.json
```

### Step 7: Delete the Policy

```bash
az storage account management-policy delete \
    --account-name $STORAGE_ACCOUNT \
    --resource-group $RESOURCE_GROUP
```

### What You Learned
- Structure of lifecycle management policy JSON
- How to create, view, modify, and delete policies
- Filter blobs by prefix and type
- Available actions: tierToCool, tierToCold, tierToArchive, delete
- How lifecycle policies are evaluated (once per day, up to 24h delay)

---

## Lab 3: Generate and Use SAS Tokens

### Objective
Create different types of SAS tokens and use them to access blobs with restricted permissions.

### Part A: Service SAS (CLI)

```bash
# Step 1: Upload a test blob
echo "This is a secret document." > /tmp/secret.txt
az storage blob upload \
    --container-name $CONTAINER_NAME \
    --name "secure/secret.txt" \
    --file /tmp/secret.txt \
    --connection-string "$CONNECTION_STRING"

# Step 2: Generate a service SAS token for the blob (read-only, 1 hour)
EXPIRY=$(date -u -v+1H '+%Y-%m-%dT%H:%MZ' 2>/dev/null || date -u -d '+1 hour' '+%Y-%m-%dT%H:%MZ')

BLOB_SAS=$(az storage blob generate-sas \
    --container-name $CONTAINER_NAME \
    --name "secure/secret.txt" \
    --permissions r \
    --expiry $EXPIRY \
    --connection-string "$CONNECTION_STRING" \
    --https-only \
    -o tsv)

echo "Blob SAS Token: $BLOB_SAS"

# Step 3: Construct the full URL
BLOB_URL="https://${STORAGE_ACCOUNT}.blob.core.windows.net/${CONTAINER_NAME}/secure/secret.txt?${BLOB_SAS}"
echo "Full URL: $BLOB_URL"

# Step 4: Access the blob using the SAS URL
curl -s "$BLOB_URL"

# Step 5: Generate a container-level SAS (list + read)
CONTAINER_SAS=$(az storage container generate-sas \
    --name $CONTAINER_NAME \
    --permissions lr \
    --expiry $EXPIRY \
    --connection-string "$CONNECTION_STRING" \
    --https-only \
    -o tsv)

echo "Container SAS Token: $CONTAINER_SAS"

# Step 6: List blobs using the container SAS
az storage blob list \
    --container-name $CONTAINER_NAME \
    --sas-token "$CONTAINER_SAS" \
    --account-name $STORAGE_ACCOUNT \
    --output table
```

### Part B: Account SAS (CLI)

```bash
# Generate an account-level SAS
ACCOUNT_SAS=$(az storage account generate-sas \
    --account-name $STORAGE_ACCOUNT \
    --services b \
    --resource-types sco \
    --permissions rl \
    --expiry $EXPIRY \
    --https-only \
    -o tsv)

echo "Account SAS Token: $ACCOUNT_SAS"

# List containers using account SAS
az storage container list \
    --account-name $STORAGE_ACCOUNT \
    --sas-token "$ACCOUNT_SAS" \
    --output table
```

### Part C: Stored Access Policy (CLI)

```bash
# Step 1: Create a stored access policy on the container
az storage container policy create \
    --container-name $CONTAINER_NAME \
    --name "read-only-policy" \
    --permissions r \
    --expiry $EXPIRY \
    --connection-string "$CONNECTION_STRING"

# Step 2: List policies
az storage container policy list \
    --container-name $CONTAINER_NAME \
    --connection-string "$CONNECTION_STRING"

# Step 3: Generate a SAS that references the stored access policy
POLICY_SAS=$(az storage blob generate-sas \
    --container-name $CONTAINER_NAME \
    --name "secure/secret.txt" \
    --policy-name "read-only-policy" \
    --connection-string "$CONNECTION_STRING" \
    -o tsv)

echo "Policy SAS Token: $POLICY_SAS"

# Step 4: Access blob using policy-based SAS
POLICY_URL="https://${STORAGE_ACCOUNT}.blob.core.windows.net/${CONTAINER_NAME}/secure/secret.txt?${POLICY_SAS}"
curl -s "$POLICY_URL"

# Step 5: Revoke access by deleting the policy
az storage container policy delete \
    --container-name $CONTAINER_NAME \
    --name "read-only-policy" \
    --connection-string "$CONNECTION_STRING"

echo "Policy deleted. SAS tokens referencing 'read-only-policy' are now invalid."

# Step 6: Verify access is revoked
curl -s "$POLICY_URL"
# Should return an AuthorizationFailure error
```

### Part D: User Delegation SAS (C# SDK)

```bash
# Create a new console project
mkdir -p /tmp/az204-sas-lab && cd /tmp/az204-sas-lab
dotnet new console
dotnet add package Azure.Storage.Blobs
dotnet add package Azure.Identity
```

Replace `Program.cs`:

```csharp
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;

// Replace with your storage account name
string accountName = Environment.GetEnvironmentVariable("STORAGE_ACCOUNT_NAME")
    ?? "YOUR_STORAGE_ACCOUNT_NAME";
string containerName = "lab-container";
string blobName = "secure/secret.txt";

// Step 1: Authenticate with Entra ID (uses az login credentials locally)
BlobServiceClient serviceClient = new BlobServiceClient(
    new Uri($"https://{accountName}.blob.core.windows.net"),
    new DefaultAzureCredential());

Console.WriteLine("Authenticated with Entra ID via DefaultAzureCredential");

// Step 2: Get user delegation key (valid for 1 day)
UserDelegationKey delegationKey = await serviceClient.GetUserDelegationKeyAsync(
    DateTimeOffset.UtcNow,
    DateTimeOffset.UtcNow.AddDays(1));

Console.WriteLine($"User delegation key obtained. Signed start: {delegationKey.SignedStartsOn}");

// Step 3: Build the SAS
BlobSasBuilder sasBuilder = new BlobSasBuilder
{
    BlobContainerName = containerName,
    BlobName = blobName,
    Resource = "b",  // "b" = blob
    StartsOn = DateTimeOffset.UtcNow,
    ExpiresOn = DateTimeOffset.UtcNow.AddHours(1),
    Protocol = SasProtocol.HttpsOnly
};
sasBuilder.SetPermissions(BlobSasPermissions.Read);

// Step 4: Generate the SAS token
string sasToken = sasBuilder
    .ToSasQueryParameters(delegationKey, accountName)
    .ToString();

Console.WriteLine($"User Delegation SAS Token: ?{sasToken}");

// Step 5: Use the SAS token
Uri sasUri = new Uri(
    $"https://{accountName}.blob.core.windows.net/{containerName}/{blobName}?{sasToken}");

BlobClient sasClient = new BlobClient(sasUri);
BlobDownloadResult result = await sasClient.DownloadContentAsync();
Console.WriteLine($"Downloaded content via User Delegation SAS: {result.Content}");

Console.WriteLine("\nUser Delegation SAS is the most secure SAS type:");
Console.WriteLine("- Signed with Entra ID credentials, not account key");
Console.WriteLine("- Maximum validity: 7 days");
Console.WriteLine("- Can be revoked by revoking the delegation key");
```

```bash
# Before running, assign the required RBAC role to your user
USER_OBJECT_ID=$(az ad signed-in-user show --query id -o tsv)

az role assignment create \
    --role "Storage Blob Data Contributor" \
    --assignee $USER_OBJECT_ID \
    --scope "/subscriptions/$(az account show --query id -o tsv)/resourceGroups/$RESOURCE_GROUP/providers/Microsoft.Storage/storageAccounts/$STORAGE_ACCOUNT"

az role assignment create \
    --role "Storage Blob Delegator" \
    --assignee $USER_OBJECT_ID \
    --scope "/subscriptions/$(az account show --query id -o tsv)/resourceGroups/$RESOURCE_GROUP/providers/Microsoft.Storage/storageAccounts/$STORAGE_ACCOUNT"

# Run the lab
export STORAGE_ACCOUNT_NAME="$STORAGE_ACCOUNT"
cd /tmp/az204-sas-lab
dotnet run
```

### What You Learned
- How to generate service, account, and user delegation SAS tokens
- How to use stored access policies for SAS management
- How to revoke SAS access by deleting the stored access policy
- How User Delegation SAS uses Entra ID instead of account keys
- Required RBAC roles: Storage Blob Data Contributor + Storage Blob Delegator

---

## Cleanup

```bash
# Delete the resource group and all resources
az group delete --name $RESOURCE_GROUP --yes --no-wait

# Clean up local temp files
rm -rf /tmp/az204-blob-lab1 /tmp/az204-sas-lab
rm -f /tmp/sample.txt /tmp/data.json /tmp/index.html
rm -f /tmp/secret.txt /tmp/downloaded-sample.txt
rm -f /tmp/log1.txt /tmp/archive1.txt /tmp/temp1.txt
rm -f /tmp/lifecycle-policy.json /tmp/lifecycle-policy-v2.json

echo "All resources cleaned up."
```
