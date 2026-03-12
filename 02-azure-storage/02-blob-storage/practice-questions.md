# Azure Blob Storage - Practice Questions

## Question 1: Access Tier Selection

A company stores financial reports that are accessed frequently during the first 30 days after creation, rarely accessed for the next 150 days, and then must be retained for 7 years for compliance. Which lifecycle management policy actions should you configure?

**A.** tierToCool after 30 days, tierToArchive after 180 days, delete after 2555 days
**B.** tierToCool after 30 days, tierToArchive after 180 days, delete after 2555 days, with `daysAfterModificationGreaterThan`
**C.** tierToArchive after 30 days, delete after 2555 days
**D.** tierToCool after 30 days, tierToCold after 90 days, tierToArchive after 180 days, delete after 2555 days

<details>
<summary>Answer</summary>

**B.** The policy should use `daysAfterModificationGreaterThan` as the condition. Moving to Cool after 30 days (when access drops), then to Archive after 180 days (when access is negligible), and deleting after 7 years (2555 days) matches the requirements. Option D is also reasonable but the question asks about "rarely accessed for the next 150 days" which does not warrant adding a Cold tier stop in between.

Key point: The lifecycle management condition `daysAfterModificationGreaterThan` counts from the last modification date. All day thresholds are cumulative from the same starting point (last modification), not from the previous tier change.
</details>

---

## Question 2: SAS Token Security

Your application needs to grant a third-party read access to a specific blob for 2 hours. You want to follow Microsoft's security best practices. Which type of SAS should you use?

**A.** Account SAS signed with the storage account key
**B.** Service SAS signed with the storage account key
**C.** User Delegation SAS signed with Microsoft Entra ID credentials
**D.** Service SAS with a stored access policy

<details>
<summary>Answer</summary>

**C.** User Delegation SAS is the most secure type recommended by Microsoft. It is signed using Entra ID credentials rather than the storage account key. If the SAS is compromised, you can revoke the user delegation key to invalidate all tokens created with it. It supports fine-grained scope (specific blob) and short expiry (2 hours).

Key point: Microsoft always recommends User Delegation SAS over account-key-based SAS tokens. User delegation SAS is limited to Blob Storage and Data Lake Storage Gen2. Maximum validity is 7 days.
</details>

---

## Question 3: Blob Types

You are building an application that writes diagnostic log entries continuously throughout the day. Each log entry is appended to the end of a file. Which blob type should you use?

**A.** Block blob
**B.** Append blob
**C.** Page blob
**D.** Any blob type will work

<details>
<summary>Answer</summary>

**B.** Append blobs are optimized for append operations. They allow you to add blocks to the end of the blob without modifying existing blocks. This makes them ideal for logging scenarios where data is only added, never modified.

Key point: Block blobs could technically work but are not optimized for append-only operations. Append blobs do NOT support modifying or deleting existing blocks, which makes them inherently suited for log data.
</details>

---

## Question 4: SDK Client Hierarchy

You need to list all blobs in a container named "reports". Which client class and method should you use?

**A.** `BlobServiceClient.GetBlobsAsync()`
**B.** `BlobContainerClient.GetBlobsAsync()`
**C.** `BlobClient.GetBlobsAsync()`
**D.** `BlobContainerClient.ListBlobsAsync()`

<details>
<summary>Answer</summary>

**B.** `BlobContainerClient.GetBlobsAsync()` is the correct method for listing blobs within a container. BlobServiceClient operates at the account level (listing containers). BlobClient operates on individual blobs. The method name is `GetBlobsAsync()`, not `ListBlobsAsync()`.

Key point: Know the SDK class hierarchy: BlobServiceClient (account) -> BlobContainerClient (container) -> BlobClient (blob). Each operates at its respective level.
</details>

---

## Question 5: Metadata Behavior

You set metadata on a blob with keys "Author" and "Department". Later, you call `SetMetadataAsync` with only the key "Category". What metadata does the blob now have?

**A.** Author, Department, and Category
**B.** Only Category
**C.** Author, Department (Category is ignored)
**D.** An error occurs because you cannot overwrite existing metadata

<details>
<summary>Answer</summary>

**B.** Setting metadata **replaces ALL existing metadata** on the blob. The call with only "Category" removes "Author" and "Department" and sets only "Category". To add a new key while preserving existing ones, you must first read the existing metadata, add the new key, and then set all keys together.

Key point: `SetMetadataAsync` is a full replacement operation, not a merge/upsert. This is a common exam trap.
</details>

---

## Question 6: Archive Rehydration

A blob in the Archive tier needs to be accessed immediately (within 1 hour). The original archived blob must remain in the Archive tier. What should you do?

**A.** Call `SetAccessTierAsync(AccessTier.Hot)` on the blob
**B.** Call `StartCopyFromUriAsync` to copy the blob to a new blob in the Hot tier with High rehydration priority
**C.** Call `SetAccessTierAsync(AccessTier.Hot, rehydratePriority: RehydratePriority.High)` on the blob
**D.** Download the blob directly from Archive

<details>
<summary>Answer</summary>

**B.** Since the requirement is to keep the original in Archive AND access data within 1 hour, you must use `StartCopyFromUriAsync` to create a copy in an online tier. This preserves the source blob in Archive. Using High priority ensures rehydration completes in under 1 hour (for blobs under 10 GB). Option C would change the original blob's tier (not preserving it in Archive). Option D is impossible -- Archive blobs cannot be read directly.

Key point: Copy-based rehydration creates a new blob while keeping the source in Archive. In-place tier change (SetAccessTier) modifies the original blob. Archive blobs cannot be read without rehydration.
</details>

---

## Question 7: Stored Access Policies

You have created 5 stored access policies on a container. You need to add a 6th policy. What should you do?

**A.** Add the 6th policy -- there is no limit
**B.** Delete one existing policy before adding the new one
**C.** Create a new container and add the policy there
**D.** Use an account SAS instead, which has no policy limit

<details>
<summary>Answer</summary>

**B.** The maximum number of stored access policies per container is 5. To add a new one, you must first delete an existing policy. When you delete a policy, all SAS tokens that reference it become invalid.

Key point: The limit of 5 stored access policies per container is a frequently tested fact. Deleting a stored access policy is the recommended way to revoke SAS tokens that reference it.
</details>

---

## Question 8: Lease Operations

Your application acquires a 30-second lease on a blob. Another application tries to delete the blob without providing the lease ID. What happens?

**A.** The delete succeeds because leases only affect write operations
**B.** The delete fails with a 409 Conflict error
**C.** The delete succeeds after the 30-second lease expires
**D.** The delete succeeds but the blob is soft-deleted

<details>
<summary>Answer</summary>

**B.** A lease provides exclusive write AND delete access. Any attempt to modify or delete a leased blob without providing the correct lease ID results in a 409 (Conflict) HTTP error. The other application must either wait for the lease to expire, obtain the lease ID, or break the lease.

Key point: Leases block both writes and deletes. Operations that only read the blob (download, get properties) are NOT blocked by a lease.
</details>

---

## Question 9: Redundancy and Read Access

Your application requires the ability to read data from a secondary region during a regional outage, without requiring a failover. Which redundancy option should you choose?

**A.** GRS
**B.** ZRS
**C.** RA-GRS
**D.** GZRS

<details>
<summary>Answer</summary>

**C.** RA-GRS (Read-Access Geo-Redundant Storage) replicates data to a secondary region and provides **read access** to the secondary endpoint without requiring a failover. Standard GRS also replicates to a secondary region but does NOT provide read access until a failover occurs. RA-GZRS would also work but was not listed.

Key point: The "RA-" prefix (Read-Access) is what enables reading from the secondary region without failover. The secondary endpoint uses the format: `<accountname>-secondary.blob.core.windows.net`. Data in the secondary region is eventually consistent.
</details>

---

## Question 10: Container Public Access

You create a container with `PublicAccessType.Blob`. What can anonymous users do?

**A.** List all containers and read all blobs
**B.** List blobs in the container and read all blobs
**C.** Read individual blobs if they know the exact URL, but cannot list blobs
**D.** Nothing -- anonymous access is always denied

<details>
<summary>Answer</summary>

**C.** `PublicAccessType.Blob` allows anonymous read access to individual blobs if the caller knows the full blob URL. It does NOT allow listing blobs in the container. `PublicAccessType.BlobContainer` would allow both listing and reading. `PublicAccessType.None` prevents all anonymous access.

Key point: There are three public access levels: None (no anonymous access), Blob (anonymous read for individual blobs only), BlobContainer (anonymous read and list). Note: Storage accounts can disable public blob access entirely at the account level, which overrides container-level settings.
</details>

---

## Question 11: Lifecycle Policy Filters

You want a lifecycle policy that moves blobs to the Cool tier after 30 days, but only for blobs in the "logs/" prefix that have a blob index tag `DataClass = Temporary`. Which filter combination should you use?

**A.** `prefixMatch` only
**B.** `blobIndexMatch` only
**C.** Both `prefixMatch` and `blobIndexMatch`
**D.** Lifecycle policies do not support blob index tags

<details>
<summary>Answer</summary>

**C.** Lifecycle management rules support both `prefixMatch` and `blobIndexMatch` filters. When both are specified, they act as a logical AND -- the rule only applies to blobs that match ALL filter conditions. The blob must be in the "logs/" prefix AND have the tag `DataClass = Temporary`.

Key point: Multiple filters in a lifecycle rule are combined with AND logic. The `blobIndexMatch` filter uses blob index tags (key-value pairs stored with the blob). The `blobTypes` filter is always required.
</details>

---

## Question 12: DefaultAzureCredential

You deploy an application to Azure App Service that accesses Blob Storage using `DefaultAzureCredential`. What must you configure?

**A.** Store the storage account key in App Service configuration
**B.** Enable managed identity on App Service and assign a Storage Blob RBAC role
**C.** Install a certificate on the App Service
**D.** Configure a SAS token in the connection string

<details>
<summary>Answer</summary>

**B.** `DefaultAzureCredential` automatically detects the environment and uses the appropriate credential. In Azure App Service, it uses the managed identity. You must: (1) enable system-assigned or user-assigned managed identity on the App Service, and (2) assign an appropriate RBAC role (e.g., Storage Blob Data Contributor) to the managed identity on the storage account.

Key point: `DefaultAzureCredential` tries credentials in order: EnvironmentCredential, ManagedIdentityCredential, VisualStudioCredential, AzureCliCredential, etc. In production Azure services, managed identity is the primary method. No secrets or keys need to be stored in application configuration.
</details>

---

## Question 13: Immutable Storage

A legal team requires that certain documents cannot be modified or deleted for regulatory compliance. After the retention period, the documents should be deletable. Which immutable storage feature should you use?

**A.** Legal hold
**B.** Time-based retention policy
**C.** Blob lease with infinite duration
**D.** Read-only RBAC role assignment

<details>
<summary>Answer</summary>

**B.** A time-based retention policy prevents modification and deletion for a specified number of days. After the retention period expires, the blobs can be deleted (but still not modified). A legal hold would work for preventing deletion but does not automatically expire -- it must be manually removed. An infinite lease could be broken or released by anyone with the right permissions, so it is not suitable for compliance.

Key point: Time-based retention policies can be locked (irreversible -- cannot be shortened or removed, only extended) or unlocked (can be modified or deleted). For regulatory compliance, the policy should be locked. Legal holds are for open-ended holds (e.g., pending litigation) with no expiration.
</details>

---

## Question 14: Static Website Hosting

You enable static website hosting on a storage account. Which container is automatically created for the website content?

**A.** `$root`
**B.** `$web`
**C.** `$static`
**D.** `public`

<details>
<summary>Answer</summary>

**B.** When you enable static website hosting, Azure creates a special container named `$web`. All static website files (HTML, CSS, JavaScript, images) must be uploaded to this container. The website is served from a different endpoint than the regular blob endpoint: `https://<account>.z<region>.web.core.windows.net/`.

Key point: The `$web` container name is a fixed, system-defined name. Files are served via the web endpoint with anonymous access, even if the container's public access level is set to None. The `$root` container is a different system container for blobs without a container prefix.
</details>

---

## Question 15: Blob Copy and ETag

You are implementing optimistic concurrency for a blob. You want to update the blob only if it has not been modified since you last read it. Which approach should you use?

**A.** Acquire a lease before updating
**B.** Use an `If-Match` condition with the blob's ETag
**C.** Use an `If-None-Match` condition with `*`
**D.** Check the `LastModified` property before updating

<details>
<summary>Answer</summary>

**B.** Optimistic concurrency uses ETags. When you read a blob, you capture its ETag. When you update, you include an `If-Match` condition with that ETag. If the blob has been modified by someone else (ETag changed), the update fails with a 412 (Precondition Failed) error, and you can handle the conflict.

```csharp
BlobProperties props = await blobClient.GetPropertiesAsync();
BlobRequestConditions conditions = new BlobRequestConditions
{
    IfMatch = props.ETag
};
await blobClient.UploadAsync(content, new BlobUploadOptions { Conditions = conditions });
```

Key point: Leases provide **pessimistic** concurrency (lock before write). ETags provide **optimistic** concurrency (detect conflicts at write time). `If-None-Match: *` is used to ensure a blob does NOT exist (create-only, prevent overwrite). `If-Match` with an ETag ensures the blob has not changed since it was last read.
</details>
