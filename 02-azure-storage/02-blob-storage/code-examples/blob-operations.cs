// =============================================================================
// AZ-204: Azure Blob Storage - Core SDK Operations
// NuGet Packages Required:
//   Azure.Storage.Blobs
//   Azure.Identity
// =============================================================================

using Azure;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

// =============================================================================
// 1. CREATING CLIENTS
// =============================================================================

// --- Option A: Connection String (simple, but less secure) ---
string connectionString = "DefaultEndpointsProtocol=https;AccountName=mystorageaccount;AccountKey=...;EndpointSuffix=core.windows.net";
BlobServiceClient serviceClient = new BlobServiceClient(connectionString);

// --- Option B: DefaultAzureCredential (recommended for production) ---
// Tries multiple auth methods in order: environment vars, managed identity,
// Visual Studio, Azure CLI, Azure PowerShell, Interactive browser
BlobServiceClient serviceClientEntra = new BlobServiceClient(
    new Uri("https://mystorageaccount.blob.core.windows.net"),
    new DefaultAzureCredential());

// --- Option C: Specific credential (e.g., Managed Identity) ---
BlobServiceClient serviceClientMI = new BlobServiceClient(
    new Uri("https://mystorageaccount.blob.core.windows.net"),
    new ManagedIdentityCredential());

// --- Getting child clients ---
BlobContainerClient containerClient = serviceClient.GetBlobContainerClient("my-container");
BlobClient blobClient = containerClient.GetBlobClient("my-blob.txt");


// =============================================================================
// 2. CONTAINER OPERATIONS
// =============================================================================

// --- Create a container ---
// PublicAccessType: None, Blob, BlobContainer
BlobContainerClient newContainer = await serviceClient.CreateBlobContainerAsync(
    "my-new-container",
    PublicAccessType.None);

// --- Create if not exists ---
await containerClient.CreateIfNotExistsAsync(PublicAccessType.None);

// --- Delete a container ---
await containerClient.DeleteAsync();
// or
await containerClient.DeleteIfExistsAsync();

// --- List containers ---
await foreach (BlobContainerItem container in serviceClient.GetBlobContainersAsync())
{
    Console.WriteLine($"Container: {container.Name}");
}


// =============================================================================
// 3. UPLOAD BLOBS
// =============================================================================

// --- Upload from file path ---
await blobClient.UploadAsync("/path/to/local/file.txt", overwrite: true);

// --- Upload from stream ---
using FileStream stream = File.OpenRead("/path/to/local/file.txt");
await blobClient.UploadAsync(stream, overwrite: true);

// --- Upload from BinaryData (for small content) ---
BinaryData content = BinaryData.FromString("Hello, Azure Blob Storage!");
await blobClient.UploadAsync(content, overwrite: true);

// --- Upload with options (set content type, metadata, tier) ---
var uploadOptions = new BlobUploadOptions
{
    HttpHeaders = new BlobHttpHeaders
    {
        ContentType = "text/plain",
        CacheControl = "max-age=3600"
    },
    Metadata = new Dictionary<string, string>
    {
        { "Author", "AZ204Student" },
        { "Category", "StudyNotes" }
    },
    AccessTier = AccessTier.Cool
};
await blobClient.UploadAsync(BinaryData.FromString("Content here"), uploadOptions);


// =============================================================================
// 4. DOWNLOAD BLOBS
// =============================================================================

// --- Download to file ---
await blobClient.DownloadToAsync("/path/to/download/file.txt");

// --- Download to stream ---
BlobDownloadResult downloadResult = await blobClient.DownloadContentAsync();
BinaryData downloadedContent = downloadResult.Content;
string textContent = downloadedContent.ToString();

// --- Download with BlobDownloadInfo (streaming, for large files) ---
BlobDownloadInfo downloadInfo = await blobClient.DownloadAsync();
using StreamReader reader = new StreamReader(downloadInfo.Content);
string allText = await reader.ReadToEndAsync();

// --- Download to a stream ---
using MemoryStream memoryStream = new MemoryStream();
await blobClient.DownloadToAsync(memoryStream);
memoryStream.Position = 0; // Reset position for reading


// =============================================================================
// 5. SET AND GET PROPERTIES
// =============================================================================

// --- Get blob properties ---
BlobProperties properties = await blobClient.GetPropertiesAsync();
Console.WriteLine($"Content Type: {properties.ContentType}");
Console.WriteLine($"Content Length: {properties.ContentLength}");
Console.WriteLine($"Last Modified: {properties.LastModified}");
Console.WriteLine($"ETag: {properties.ETag}");
Console.WriteLine($"Blob Type: {properties.BlobType}");
Console.WriteLine($"Access Tier: {properties.AccessTier}");
Console.WriteLine($"Lease Status: {properties.LeaseStatus}");
Console.WriteLine($"Created On: {properties.CreatedOn}");

// --- Set HTTP headers (system properties) ---
BlobHttpHeaders headers = new BlobHttpHeaders
{
    ContentType = "application/json",
    ContentEncoding = "utf-8",
    CacheControl = "no-cache",
    ContentDisposition = "attachment; filename=\"data.json\"",
    ContentLanguage = "en-US"
};
await blobClient.SetHttpHeadersAsync(headers);


// =============================================================================
// 6. SET AND GET METADATA
// =============================================================================

// --- Set metadata (replaces ALL existing metadata) ---
IDictionary<string, string> metadata = new Dictionary<string, string>
{
    { "Department", "Engineering" },
    { "Project", "AZ204Prep" },
    { "CreatedBy", "StudentApp" }
};
await blobClient.SetMetadataAsync(metadata);

// --- Get metadata ---
BlobProperties propsWithMeta = await blobClient.GetPropertiesAsync();
foreach (var kvp in propsWithMeta.Metadata)
{
    Console.WriteLine($"  {kvp.Key} = {kvp.Value}");
}

// --- Set container metadata ---
await containerClient.SetMetadataAsync(new Dictionary<string, string>
{
    { "Environment", "Development" },
    { "Purpose", "ExamPrep" }
});

// --- Get container properties and metadata ---
BlobContainerProperties containerProps = await containerClient.GetPropertiesAsync();
foreach (var kvp in containerProps.Metadata)
{
    Console.WriteLine($"  {kvp.Key} = {kvp.Value}");
}


// =============================================================================
// 7. LIST BLOBS
// =============================================================================

// --- Simple listing ---
await foreach (BlobItem blob in containerClient.GetBlobsAsync())
{
    Console.WriteLine($"Blob: {blob.Name}, Size: {blob.Properties.ContentLength}");
}

// --- List with prefix filter ---
await foreach (BlobItem blob in containerClient.GetBlobsAsync(prefix: "logs/2024/"))
{
    Console.WriteLine($"Log blob: {blob.Name}");
}

// --- List with traits (include metadata, snapshots, etc.) ---
await foreach (BlobItem blob in containerClient.GetBlobsAsync(
    traits: BlobTraits.Metadata | BlobTraits.Tags,
    prefix: "documents/"))
{
    Console.WriteLine($"Blob: {blob.Name}");
    if (blob.Metadata != null)
    {
        foreach (var kvp in blob.Metadata)
        {
            Console.WriteLine($"  Metadata: {kvp.Key} = {kvp.Value}");
        }
    }
}

// --- List with pagination (using pages) ---
var pages = containerClient.GetBlobsAsync().AsPages(pageSizeHint: 10);
await foreach (Page<BlobItem> page in pages)
{
    Console.WriteLine($"--- Page (continuation token: {page.ContinuationToken}) ---");
    foreach (BlobItem blob in page.Values)
    {
        Console.WriteLine($"  Blob: {blob.Name}");
    }
}

// --- List blobs by hierarchy (virtual directories) ---
await foreach (BlobHierarchyItem item in containerClient.GetBlobsByHierarchyAsync(
    delimiter: "/", prefix: "logs/"))
{
    if (item.IsPrefix)
    {
        Console.WriteLine($"Virtual directory: {item.Prefix}");
    }
    else
    {
        Console.WriteLine($"Blob: {item.Blob.Name}");
    }
}


// =============================================================================
// 8. COPY BLOBS
// =============================================================================

// --- Copy blob within the same account ---
BlobClient sourceBlobClient = containerClient.GetBlobClient("source-blob.txt");
BlobClient destBlobClient = containerClient.GetBlobClient("dest-blob.txt");

// Start async copy
CopyFromUriOperation copyOperation = await destBlobClient.StartCopyFromUriAsync(
    sourceBlobClient.Uri);

// Wait for completion
await copyOperation.WaitForCompletionAsync();
Console.WriteLine($"Copy status: {copyOperation.HasCompleted}");

// --- Copy blob between containers ---
BlobContainerClient sourceContainer = serviceClient.GetBlobContainerClient("source-container");
BlobContainerClient destContainer = serviceClient.GetBlobContainerClient("dest-container");

BlobClient sourceBlob = sourceContainer.GetBlobClient("file.txt");
BlobClient destBlob = destContainer.GetBlobClient("file-copy.txt");

CopyFromUriOperation crossContainerCopy = await destBlob.StartCopyFromUriAsync(sourceBlob.Uri);
await crossContainerCopy.WaitForCompletionAsync();

// --- Synchronous copy (for blobs within the same account or accessible via URL) ---
// SyncCopyFromUri copies the blob synchronously (blocks until complete)
await destBlobClient.SyncCopyFromUriAsync(sourceBlobClient.Uri);


// =============================================================================
// 9. DELETE BLOBS
// =============================================================================

// --- Delete a blob ---
await blobClient.DeleteAsync();

// --- Delete if exists ---
bool deleted = await blobClient.DeleteIfExistsAsync();

// --- Delete with snapshots ---
await blobClient.DeleteAsync(DeleteSnapshotsOption.IncludeSnapshots);
// DeleteSnapshotsOption.IncludeSnapshots - deletes blob AND all snapshots
// DeleteSnapshotsOption.OnlySnapshots    - deletes only snapshots, keeps base blob


// =============================================================================
// 10. SNAPSHOTS
// =============================================================================

// --- Create a snapshot ---
BlobClient snapshotBlob = await blobClient.CreateSnapshotAsync();
Console.WriteLine($"Snapshot created: {snapshotBlob.Uri}");

// --- List blobs including snapshots ---
await foreach (BlobItem blob in containerClient.GetBlobsAsync(
    states: BlobStates.Snapshots))
{
    Console.WriteLine($"Blob: {blob.Name}, Snapshot: {blob.Snapshot}");
}


// =============================================================================
// 11. ACCESS TIER OPERATIONS
// =============================================================================

// --- Set access tier ---
await blobClient.SetAccessTierAsync(AccessTier.Cool);

// --- Set tier to Archive ---
await blobClient.SetAccessTierAsync(AccessTier.Archive);

// --- Rehydrate from Archive to Hot with high priority ---
await blobClient.SetAccessTierAsync(
    AccessTier.Hot,
    rehydratePriority: RehydratePriority.High);

// --- Check rehydration status ---
BlobProperties archiveProps = await blobClient.GetPropertiesAsync();
Console.WriteLine($"Archive Status: {archiveProps.ArchiveStatus}");
// Possible values: rehydrate-pending-to-hot, rehydrate-pending-to-cool, null (not rehydrating)
