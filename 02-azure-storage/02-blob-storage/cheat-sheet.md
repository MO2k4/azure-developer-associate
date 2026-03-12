# Azure Blob Storage - Cheat Sheet

## Access Tier Comparison

| | Hot | Cool | Cold | Archive |
|---|---|---|---|---|
| **Storage cost** | Highest | Lower | Even lower | Lowest |
| **Access cost** | Lowest | Higher | Even higher | Highest |
| **Minimum retention** | None | 30 days | 90 days | 180 days |
| **Access latency** | Milliseconds | Milliseconds | Milliseconds | Hours (rehydration) |
| **Account default?** | Yes | Yes | Yes | No (blob-level only) |
| **Supported blob types** | Block | Block | Block | Block |
| **Early deletion fee** | No | Yes | Yes | Yes |
| **Rehydration needed** | No | No | No | Yes |

**Rehydration priorities**: Standard (up to 15 hours) | High (under 1 hour for < 10 GB, costs more)

---

## Storage Redundancy Comparison

| Option | Copies | Zones | Regions | Read from Secondary | Durability |
|--------|--------|-------|---------|---------------------|------------|
| **LRS** | 3 | 1 | 1 | No | 11 nines |
| **ZRS** | 3 | 3 | 1 | No | 12 nines |
| **GRS** | 6 | 1+1 | 2 | No (failover only) | 16 nines |
| **GZRS** | 6 | 3+1 | 2 | No (failover only) | 16 nines |
| **RA-GRS** | 6 | 1+1 | 2 | Yes | 16 nines |
| **RA-GZRS** | 6 | 3+1 | 2 | Yes | 16 nines |

**Secondary endpoint**: `<account>-secondary.blob.core.windows.net` (RA-GRS/RA-GZRS only)

---

## Blob Types Quick Reference

| Type | Max Size | Operations | Use Case |
|------|----------|------------|----------|
| **Block blob** | ~190.7 TiB | Upload in blocks, supports all tiers | General files, images, videos |
| **Append blob** | ~195 GiB | Append only (no modify/delete blocks) | Logging, audit trails |
| **Page blob** | 8 TiB | Random read/write (512-byte pages) | VHD disks, databases |

---

## SDK Class Hierarchy

```
BlobServiceClient              -- Account level
  ├── CreateBlobContainerAsync()
  ├── GetBlobContainerClient()
  ├── GetBlobContainersAsync()
  └── GetUserDelegationKeyAsync()

BlobContainerClient            -- Container level
  ├── CreateAsync() / CreateIfNotExistsAsync()
  ├── DeleteAsync() / DeleteIfExistsAsync()
  ├── GetBlobClient()
  ├── GetBlobsAsync()
  ├── GetBlobsByHierarchyAsync()
  ├── SetMetadataAsync()
  ├── SetAccessPolicyAsync()
  └── GetBlobLeaseClient()

BlobClient                     -- Blob level
  ├── UploadAsync()
  ├── DownloadAsync() / DownloadContentAsync()
  ├── DownloadToAsync()
  ├── DeleteAsync() / DeleteIfExistsAsync()
  ├── GetPropertiesAsync()
  ├── SetMetadataAsync()
  ├── SetHttpHeadersAsync()
  ├── SetAccessTierAsync()
  ├── StartCopyFromUriAsync()
  ├── CreateSnapshotAsync()
  └── GetBlobLeaseClient()

BlobLeaseClient                -- Lease operations
  ├── AcquireAsync()
  ├── RenewAsync()
  ├── ReleaseAsync()
  ├── BreakAsync()
  └── ChangeAsync()
```

---

## SAS Token Types

| Type | Signed With | Scope | Max Duration | Revocation |
|------|------------|-------|--------------|------------|
| **Account SAS** | Account key | Multiple services | No limit | Rotate key or use stored policy |
| **Service SAS** | Account key | Single service | No limit | Delete stored access policy or rotate key |
| **User Delegation SAS** | Entra ID | Blob / ADLS Gen2 only | **7 days** | Revoke delegation key |

**Microsoft recommendation**: Always prefer User Delegation SAS.

**Stored access policies**: Max 5 per container. Can modify/revoke SAS after issuance.

---

## Key Azure CLI Commands

### Storage Account

```bash
# Create storage account
az storage account create --name <name> --resource-group <rg> --sku Standard_LRS --kind StorageV2

# Get connection string
az storage account show-connection-string --name <name> --resource-group <rg>

# Update default access tier
az storage account update --name <name> --resource-group <rg> --access-tier Cool

# List storage accounts
az storage account list --resource-group <rg> --output table
```

### Containers

```bash
# Create container
az storage container create --name <name> --connection-string "<conn>"

# Delete container
az storage container delete --name <name> --connection-string "<conn>"

# List containers
az storage container list --connection-string "<conn>" --output table

# Set container public access
az storage container set-permission --name <name> --public-access blob --connection-string "<conn>"
```

### Blobs

```bash
# Upload
az storage blob upload --container-name <c> --name <blob> --file <path> --connection-string "<conn>"

# Download
az storage blob download --container-name <c> --name <blob> --file <path> --connection-string "<conn>"

# List
az storage blob list --container-name <c> --connection-string "<conn>" --output table

# Delete
az storage blob delete --container-name <c> --name <blob> --connection-string "<conn>"

# Set tier
az storage blob set-tier --container-name <c> --name <blob> --tier Cool --connection-string "<conn>"

# Set metadata
az storage blob metadata update --container-name <c> --name <blob> --metadata key1=val1 key2=val2 --connection-string "<conn>"

# Show properties
az storage blob show --container-name <c> --name <blob> --connection-string "<conn>"
```

### Lifecycle Management

```bash
# Create/update policy
az storage account management-policy create --account-name <name> --resource-group <rg> --policy @policy.json

# Show policy
az storage account management-policy show --account-name <name> --resource-group <rg>

# Delete policy
az storage account management-policy delete --account-name <name> --resource-group <rg>
```

### SAS Tokens

```bash
# Blob SAS
az storage blob generate-sas --container-name <c> --name <blob> --permissions r --expiry <datetime> --connection-string "<conn>"

# Container SAS
az storage container generate-sas --name <c> --permissions rl --expiry <datetime> --connection-string "<conn>"

# Account SAS
az storage account generate-sas --account-name <name> --services b --resource-types sco --permissions rl --expiry <datetime>
```

---

## Lifecycle Policy Actions Reference

| Action | Applies To | Description |
|--------|-----------|-------------|
| `tierToCool` | baseBlob, snapshot, version | Move to Cool tier |
| `tierToCold` | baseBlob, snapshot, version | Move to Cold tier |
| `tierToArchive` | baseBlob, snapshot, version | Move to Archive tier |
| `delete` | baseBlob, snapshot, version | Delete the blob/snapshot/version |
| `enableAutoTierToHotFromCool` | baseBlob | Auto-move back to Hot on access |

**Conditions**: `daysAfterModificationGreaterThan`, `daysAfterCreationGreaterThan`, `daysAfterLastAccessTimeGreaterThan`, `daysAfterLastTierChangeGreaterThan`

**Filters**: `blobTypes` (required), `prefixMatch` (optional), `blobIndexMatch` (optional)

---

## RBAC Roles for Blob Storage

| Role | Permissions |
|------|-------------|
| **Storage Blob Data Owner** | Full access + manage RBAC |
| **Storage Blob Data Contributor** | Read, write, delete blobs |
| **Storage Blob Data Reader** | Read-only access |
| **Storage Blob Delegator** | Get user delegation key (for user delegation SAS) |

---

## Exam Gotchas

1. **SetMetadata replaces ALL metadata.** It does not merge. You must include all key-value pairs each time.

2. **Archive tier is blob-level only.** You cannot set Archive as the default account-level tier. Only Hot, Cool, and Cold can be set as defaults.

3. **User Delegation SAS max validity is 7 days.** Account SAS and Service SAS have no inherent max duration.

4. **Max 5 stored access policies per container.** Not per account, not per blob -- per container.

5. **Lifecycle policies run once per day** and may take up to 24 hours to execute after rule conditions are met.

6. **Only block blobs support access tiers.** Append blobs and page blobs do not support tiering.

7. **Append blobs only support the `delete` action** in lifecycle policies. No tiering actions.

8. **Lease duration**: 15-60 seconds, or infinite (-1). Nothing in between. Not 5 seconds, not 120 seconds.

9. **Archive blobs cannot be read directly.** You must rehydrate first (change tier or copy to online tier).

10. **Static website container is `$web`**, endpoint is `*.web.core.windows.net` (different from `*.blob.core.windows.net`).

11. **PublicAccessType.Blob** allows reading individual blobs by URL but does NOT allow listing. **PublicAccessType.BlobContainer** allows both.

12. **Copy-based rehydration** keeps the source blob in Archive. **In-place tier change** modifies the original blob.

13. **DefaultAzureCredential** in Azure App Service uses managed identity. You must enable managed identity AND assign an RBAC role.

14. **daysAfterModificationGreaterThan** counts from blob's last modification date, not from when the policy was created. All day thresholds in a rule are relative to the same starting point.

15. **Container names**: 3-63 characters, lowercase letters, numbers, and hyphens only. Must start with a letter or number.

16. **Metadata keys** must conform to C# identifier naming conventions. They are case-insensitive. Total metadata per blob: 8 KB max.

17. **GRS vs RA-GRS**: Both replicate to a secondary region, but only RA-GRS allows reading from the secondary WITHOUT a failover.

18. **Optimistic concurrency** uses ETags + `If-Match`. **Pessimistic concurrency** uses leases. Know when to use each.

19. **Object replication** requires versioning AND change feed enabled on both source and destination accounts.

20. **Immutable storage**: Locked time-based retention policies are **irreversible** -- they can be extended but never shortened or deleted.
