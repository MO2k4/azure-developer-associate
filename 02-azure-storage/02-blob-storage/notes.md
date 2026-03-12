# Azure Blob Storage - Comprehensive Study Notes

## 1. Blob Storage Overview

Azure Blob Storage is an object storage solution designed for storing large amounts of unstructured data: text, binary data, images, documents, streaming media, backups, and logs.

### Resource Hierarchy

```
Storage Account
  └── Container (like a folder/directory)
        └── Blob (the actual data object)
```

- **Storage Account**: Provides a unique namespace in Azure. Every object has an address that includes the account name. The combination of account name and blob endpoint forms the base address.
  - Format: `https://<storage-account-name>.blob.core.windows.net`
- **Container**: Organizes blobs, similar to a directory in a file system. A storage account can contain an unlimited number of containers. A container name must be a valid DNS name (3-63 characters, lowercase letters, numbers, hyphens).
- **Blob**: The actual file/data stored. A container can store an unlimited number of blobs.

### Full Blob URL Format

```
https://<account>.blob.core.windows.net/<container>/<blob>
```

Example:
```
https://mystorageaccount.blob.core.windows.net/images/photo.jpg
```

---

## 2. Storage Account Types

| Type | Supported Services | Performance | Redundancy Options | Use Case |
|------|-------------------|-------------|-------------------|----------|
| **Standard general-purpose v2 (GPv2)** | Blob, Queue, Table, File, Data Lake | Standard | LRS, ZRS, GRS, RA-GRS, GZRS, RA-GZRS | Most scenarios (recommended default) |
| **Premium block blobs** | Blob Storage (block blobs, append blobs) | Premium (SSD) | LRS, ZRS | Low-latency, high transaction rates |
| **Premium page blobs** | Page blobs only | Premium (SSD) | LRS | Unmanaged VM disks, databases |
| **Premium file shares** | Azure Files only | Premium (SSD) | LRS, ZRS | Enterprise file shares |

**Exam tip**: Standard GPv2 is the recommended account type for most scenarios. Premium accounts do NOT support access tiers (Hot/Cool/Archive). Premium block blob accounts support block blobs and append blobs only.

---

## 3. Access Tiers

Access tiers optimize storage costs based on data access patterns. They can be set at the **account level** (default tier) or at the **individual blob level**.

### Tier Comparison

| Tier | Storage Cost | Access Cost | Minimum Retention | Access Latency | Account-Level Default? |
|------|-------------|-------------|-------------------|----------------|----------------------|
| **Hot** | Highest | Lowest | None | Milliseconds | Yes |
| **Cool** | Lower | Higher | 30 days | Milliseconds | Yes |
| **Cold** | Even lower | Even higher | 90 days | Milliseconds | Yes |
| **Archive** | Lowest | Highest | 180 days | Hours (rehydration required) | No (blob-level only) |

### Key Facts for the Exam

- **Hot**: Optimized for data accessed frequently. Default tier for new storage accounts.
- **Cool**: Optimized for data stored at least 30 days and accessed infrequently. Lower storage cost, higher access cost.
- **Cold**: Optimized for data stored at least 90 days and accessed rarely. Lower storage cost than Cool, higher access cost.
- **Archive**: Optimized for data stored at least 180 days. Data is stored offline and must be **rehydrated** before access.
- **Early deletion penalty**: If a blob is deleted or moved to a different tier before the minimum retention period, you are charged an early deletion fee equivalent to the remaining days.
- **Archive rehydration options**:
  - **Copy to an online tier** (Hot or Cool) using `Copy Blob` operation - creates a new blob in the target tier while the source remains in Archive. **Preferred method.**
  - **Change the blob's tier** using `Set Blob Tier` - changes the blob in place. Can take up to 15 hours.
  - Rehydration priority: **Standard** (up to 15 hours) or **High** (under 1 hour for blobs under 10 GB, but more expensive).
- **Only block blobs** support all four tiers. Page blobs and append blobs do NOT support access tiers.
- **Archive tier cannot be set as the default account tier.** It can only be set at the blob level.

---

## 4. Blob Types

### Block Blobs
- Composed of blocks, each identified by a block ID
- Maximum block size: 4000 MiB (for service version 2019-12-12 and later)
- Maximum blob size: approximately 190.7 TiB (4000 MiB x 50,000 blocks)
- Optimized for uploading large amounts of data efficiently
- Support all access tiers (Hot, Cool, Cold, Archive)
- **Use cases**: Text files, images, videos, documents, any unstructured data

### Append Blobs
- Optimized for append operations (adding data to the end)
- Do NOT support modifying or deleting existing blocks
- **Use cases**: Logging, audit trails, telemetry data

### Page Blobs
- Collection of 512-byte pages
- Maximum size: 8 TiB
- Optimized for random read/write operations
- **Use cases**: Virtual hard drive (VHD) files for Azure VMs, databases
- Only supported in Standard GPv2 and Premium page blob accounts

**Exam tip**: Know which blob type to recommend for a given scenario. Logging = Append blob. VM disks = Page blob. Everything else = Block blob.

---

## 5. Storage Redundancy

### Redundancy Options

| Option | Description | Durability (nines) | Regions |
|--------|-------------|-------------------|---------|
| **LRS** (Locally Redundant Storage) | 3 copies within a single datacenter | 11 nines | Single region |
| **ZRS** (Zone-Redundant Storage) | 3 copies across 3 availability zones | 12 nines | Single region |
| **GRS** (Geo-Redundant Storage) | LRS in primary + LRS in secondary region | 16 nines | Two regions |
| **GZRS** (Geo-Zone-Redundant Storage) | ZRS in primary + LRS in secondary region | 16 nines | Two regions |
| **RA-GRS** (Read-Access GRS) | GRS + read access to secondary | 16 nines | Two regions (read from secondary) |
| **RA-GZRS** (Read-Access GZRS) | GZRS + read access to secondary | 16 nines | Two regions (read from secondary) |

### Key Facts

- **LRS**: Cheapest, but no protection against datacenter failure.
- **ZRS**: Protects against single zone failure. Recommended for high availability.
- **GRS/GZRS**: Protects against regional outages. Secondary region data is NOT readable unless failover occurs (or RA- variant is used).
- **RA-GRS/RA-GZRS**: Allows reading from secondary region via `-secondary` endpoint (e.g., `mystorageaccount-secondary.blob.core.windows.net`). Data is eventually consistent (replication lag).
- Secondary region is determined by Azure based on region pairs. You cannot choose it.

---

## 6. Security

### Authentication Methods

#### 1. Storage Account Keys
- Two 512-bit keys per storage account (key1 and key2)
- Full access to the storage account (equivalent to root password)
- Can be rotated independently
- **Best practice**: Rotate regularly, store in Azure Key Vault, do NOT embed in code

#### 2. Shared Access Signatures (SAS)

A SAS provides secure delegated access to resources without sharing account keys.

**Three types of SAS:**

| SAS Type | Signed With | Scope | Best For |
|----------|------------|-------|----------|
| **Account SAS** | Storage account key | Account-level (multiple services) | Broad access to multiple services |
| **Service SAS** | Storage account key | Single service (Blob, Queue, Table, File) | Access to specific service resources |
| **User Delegation SAS** | Microsoft Entra ID credentials | Blob and Data Lake Storage Gen2 only | **Most secure** - recommended by Microsoft |

**SAS Token Components (query parameters):**
- `sv` - Storage service version
- `ss` - Services (b=blob, q=queue, t=table, f=file)
- `srt` - Resource types (s=service, c=container, o=object)
- `sp` - Permissions (r=read, w=write, d=delete, l=list, a=add, c=create, u=update, p=process)
- `se` - Expiry time (UTC)
- `st` - Start time (UTC)
- `sip` - Allowed IP address or range
- `spr` - Allowed protocol (https or https,http)
- `sig` - Signature (HMAC-SHA256)

**Exam tip**: User Delegation SAS is the most secure type because it uses Entra ID credentials instead of account keys, supports revocation via `Revoke-AzStorageAccountUserDelegationKeys`, and is limited to 7 days maximum validity.

#### 3. Stored Access Policies
- Defined at the **container level** for service SAS
- Provide an additional level of control by grouping SAS constraints
- Allow you to modify or revoke a SAS after it has been issued
- Maximum of **5 stored access policies** per container
- Can define: start time, expiry time, and permissions
- The SAS references the policy by name; changing/deleting the policy effectively revokes all SAS tokens that reference it

#### 4. Microsoft Entra ID + RBAC
- **Recommended approach** for production applications
- Use `DefaultAzureCredential` from `Azure.Identity` NuGet package
- Built-in RBAC roles:
  - `Storage Blob Data Owner` - Full access (read, write, delete, RBAC management)
  - `Storage Blob Data Contributor` - Read, write, delete (no RBAC management)
  - `Storage Blob Data Reader` - Read-only access
  - `Storage Blob Delegator` - Can get user delegation key (needed for user delegation SAS)
- Role assignments can be scoped to: management group, subscription, resource group, storage account, or individual container

---

## 7. Blob Lifecycle Management

Lifecycle management policies automate the transition of blobs between access tiers and deletion of expired data.

### Policy Structure

```json
{
  "rules": [
    {
      "enabled": true,
      "name": "rule-name",
      "type": "Lifecycle",
      "definition": {
        "actions": {
          "baseBlob": {
            "tierToCool": { "daysAfterModificationGreaterThan": 30 },
            "tierToCold": { "daysAfterModificationGreaterThan": 60 },
            "tierToArchive": { "daysAfterModificationGreaterThan": 90 },
            "delete": { "daysAfterModificationGreaterThan": 365 }
          },
          "snapshot": {
            "tierToCool": { "daysAfterCreationGreaterThan": 30 },
            "delete": { "daysAfterCreationGreaterThan": 90 }
          },
          "version": {
            "tierToCool": { "daysAfterCreationGreaterThan": 30 },
            "delete": { "daysAfterCreationGreaterThan": 90 }
          }
        },
        "filters": {
          "blobTypes": ["blockBlob"],
          "prefixMatch": ["container1/log", "container2/backup"],
          "blobIndexMatch": [
            {
              "name": "tag-key",
              "op": "==",
              "value": "tag-value"
            }
          ]
        }
      }
    }
  ]
}
```

### Rule Components

**Filters:**
- `blobTypes` - Required. Array of blob types: `blockBlob`, `appendBlob`
- `prefixMatch` - Optional. Array of container/blob name prefixes to match
- `blobIndexMatch` - Optional. Array of blob index tag conditions

**Actions (for base blobs):**
- `tierToCool` - Move to Cool tier
- `tierToCold` - Move to Cold tier
- `tierToArchive` - Move to Archive tier
- `delete` - Delete the blob
- `enableAutoTierToHotFromCool` - Move back to Hot when accessed

**Conditions:**
- `daysAfterModificationGreaterThan` - Days since last modification
- `daysAfterCreationGreaterThan` - Days since creation
- `daysAfterLastAccessTimeGreaterThan` - Days since last access (requires last access time tracking enabled)
- `daysAfterLastTierChangeGreaterThan` - Days since last tier change

**Exam tip**: Lifecycle management policies only apply to block blobs and append blobs. Only block blobs support tiering actions. Append blobs only support the `delete` action. The policy runs once per day and may take up to 24 hours to take effect.

---

## 8. Properties and Metadata

### System Properties
- Maintained by the storage service automatically
- Some are read-only, some are read-write
- Correspond to standard HTTP headers

| Property | HTTP Header | Read/Write |
|----------|------------|------------|
| `ContentType` | `Content-Type` | Read-Write |
| `ContentEncoding` | `Content-Encoding` | Read-Write |
| `ContentLanguage` | `Content-Language` | Read-Write |
| `CacheControl` | `Cache-Control` | Read-Write |
| `ContentDisposition` | `Content-Disposition` | Read-Write |
| `ContentHash` (MD5) | `Content-MD5` | Read-Write |
| `LastModified` | `Last-Modified` | Read-Only |
| `ETag` | `ETag` | Read-Only |
| `CreatedOn` | `x-ms-creation-time` | Read-Only |
| `BlobType` | `x-ms-blob-type` | Read-Only |
| `LeaseStatus` | `x-ms-lease-status` | Read-Only |

### User-Defined Metadata
- Key-value pairs associated with a blob or container
- Keys must adhere to C# identifier naming conventions
- Keys are case-insensitive
- Maximum size: 8 KB total (all key-value pairs combined)
- Stored as HTTP headers with `x-ms-meta-` prefix

### REST API Operations

```
# Get properties and metadata
GET/HEAD https://<account>.blob.core.windows.net/<container>/<blob>
  ?comp=metadata    (metadata only)

# Set metadata
PUT https://<account>.blob.core.windows.net/<container>/<blob>
  ?comp=metadata
  x-ms-meta-key1: value1
  x-ms-meta-key2: value2

# Set properties
PUT https://<account>.blob.core.windows.net/<container>/<blob>
  ?comp=properties
  x-ms-blob-content-type: text/plain
```

**Exam tip**: Setting metadata replaces ALL existing metadata. You must include all desired key-value pairs in every set operation. To clear metadata, call Set Metadata with no metadata headers.

---

## 9. SDK Operations

### Client Class Hierarchy

```
BlobServiceClient          → Manages the storage account
  ├── GetBlobContainerClient()
  └── CreateBlobContainerAsync()

BlobContainerClient        → Manages a specific container
  ├── GetBlobClient()
  ├── CreateAsync()
  ├── DeleteAsync()
  ├── GetBlobsAsync()        → List blobs
  └── SetMetadataAsync()

BlobClient                 → Manages a specific blob
  ├── UploadAsync()
  ├── DownloadAsync()
  ├── DownloadContentAsync()  → Small blobs (downloads to memory)
  ├── DeleteAsync()
  ├── GetPropertiesAsync()
  ├── SetMetadataAsync()
  ├── SetHttpHeadersAsync()
  ├── SetAccessTierAsync()
  ├── StartCopyFromUriAsync()
  └── GetBlobLeaseClient()
```

### Creating Clients

```csharp
// Using connection string
BlobServiceClient serviceClient = new BlobServiceClient(connectionString);

// Using DefaultAzureCredential (recommended for production)
BlobServiceClient serviceClient = new BlobServiceClient(
    new Uri("https://account.blob.core.windows.net"),
    new DefaultAzureCredential());

// Get container and blob clients
BlobContainerClient containerClient = serviceClient.GetBlobContainerClient("my-container");
BlobClient blobClient = containerClient.GetBlobClient("my-blob.txt");
```

### Common Operations

See `code-examples/blob-operations.cs` for complete examples.

---

## 10. Leases (Pessimistic Concurrency)

A lease establishes a lock on a blob or container for write and delete operations.

### Lease Operations

| Operation | Description |
|-----------|-------------|
| **Acquire** | Obtain a lease. Duration: 15-60 seconds, or infinite (-1) |
| **Renew** | Renew an existing lease |
| **Change** | Change the lease ID |
| **Release** | Release the lease (others can immediately acquire) |
| **Break** | Break the lease (others can acquire after break period expires) |

### Key Facts

- A lease provides **exclusive write access** to a blob. A blob with an active lease cannot be modified or deleted without providing the lease ID.
- **Acquire** returns a lease ID (GUID) that must be included in subsequent write/delete requests.
- **Infinite leases** (`duration = -1`) never expire; they must be explicitly released or broken.
- **Break** vs **Release**: Break allows a grace period before others can acquire. Release makes the lock immediately available.
- Leases can be applied to both **blobs** and **containers**.
- Container leases prevent the container from being deleted.

```csharp
BlobLeaseClient leaseClient = blobClient.GetBlobLeaseClient();
BlobLease lease = await leaseClient.AcquireAsync(TimeSpan.FromSeconds(30));
string leaseId = lease.LeaseId;

// Modify blob using the lease
await blobClient.UploadAsync(content, new BlobUploadOptions
{
    Conditions = new BlobRequestConditions { LeaseId = leaseId }
});

// Release when done
await leaseClient.ReleaseAsync();
```

---

## 11. Immutable Storage

Immutable storage for Azure Blob Storage enables users to store business-critical data in a WORM (Write Once, Read Many) state.

### Time-Based Retention Policy
- Specifies the number of days data must be retained
- During the retention period, blobs can be created and read but NOT modified or deleted
- Policy can be in **unlocked** state (can be extended or deleted) or **locked** state (can only be extended, never shortened or deleted)
- Locking is irreversible

### Legal Hold
- Applies a hold that prevents modification and deletion until explicitly cleared
- Uses tags (strings) to identify the hold
- Does not require a retention period - remains until removed
- Multiple legal hold tags can be applied

### Key Facts
- Immutable policies are set at the **container level** or **version level**
- Both time-based retention and legal holds can coexist on a container
- Immutable storage is supported for all access tiers (Hot, Cool, Cold, Archive)
- When a legal hold is in effect AND a time-based retention policy has expired, the blob still cannot be deleted until the legal hold is cleared

---

## 12. Object Replication, Versioning, Soft Delete, and Snapshots

### Object Replication
- Asynchronously copies block blobs between source and destination storage accounts
- Requires blob versioning and change feed enabled on both accounts
- Does NOT support blob snapshots
- Source and destination can be in different regions
- Reduces latency by replicating data closer to users

### Blob Versioning
- Automatically maintains previous versions of a blob when it is modified or deleted
- Each version has a version ID (timestamp-based)
- Can be used to restore a previous version
- Must be enabled at the storage account level

### Soft Delete
- **Blob soft delete**: Retains deleted blobs for a specified retention period (1-365 days)
- **Container soft delete**: Retains deleted containers for a specified retention period (1-365 days)
- Soft-deleted data can be restored within the retention window
- Prevents accidental deletion

### Snapshots
- A read-only copy of a blob at a point in time
- Snapshot URI: `https://<account>.blob.core.windows.net/<container>/<blob>?snapshot=<datetime>`
- Snapshots are billed based on unique data (delta from base blob)
- Deleting the base blob does NOT automatically delete snapshots (must be explicitly deleted or use `DeleteSnapshotsOption.IncludeSnapshots`)

---

## 13. Static Website Hosting

Azure Blob Storage can host static websites (HTML, CSS, JavaScript, images).

### Configuration
- Enable static website hosting on the storage account
- Specify the **index document** (e.g., `index.html`) and **error document** (e.g., `404.html`)
- Content is served from a special container named **`$web`**
- The primary endpoint is: `https://<account>.z<region-code>.web.core.windows.net/`

### Key Facts
- Static website hosting creates a `$web` container automatically
- Files in `$web` are served via anonymous (public) access through the web endpoint
- Azure CDN can be configured in front of the static website for custom domains and HTTPS
- Does NOT support server-side code (no ASP.NET, PHP, etc.) -- only static content
- CORS rules can be configured on the storage account
- Custom domains are supported via Azure CDN or DNS CNAME mapping

**Exam tip**: Static website hosting uses a **different endpoint** than the regular blob endpoint. The web endpoint (`*.web.core.windows.net`) serves files as web pages. The blob endpoint (`*.blob.core.windows.net`) serves the same files as blob downloads.
