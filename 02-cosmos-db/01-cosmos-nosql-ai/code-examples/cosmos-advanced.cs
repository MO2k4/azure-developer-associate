// =============================================================================
// Azure Cosmos DB -- Advanced SDK Operations (.NET v3)
// AZ-204 Exam Reference
// =============================================================================

using Microsoft.Azure.Cosmos;
using System.Net;

// =============================================================================
// 1. Setting Consistency Level Per Request
// =============================================================================

// Account-level consistency is set in the Azure portal (default: Session).
// You can WEAKEN (relax) the consistency per request, but never strengthen it
// beyond the account level.

CosmosClient client = new CosmosClient(
    "https://myaccount.documents.azure.com:443/",
    "mykey==",
    new CosmosClientOptions
    {
        // Override account-level consistency for ALL requests from this client
        ConsistencyLevel = ConsistencyLevel.Eventual
    }
);

Container container = client.GetContainer("MyDatabase", "MyContainer");

// Override consistency for a SINGLE read request
ItemResponse<Product> response = await container.ReadItemAsync<Product>(
    id: "product-001",
    partitionKey: new PartitionKey("electronics"),
    requestOptions: new ItemRequestOptions
    {
        ConsistencyLevel = ConsistencyLevel.Strong  // Only if account level >= Strong
    }
);

// Override consistency for a query
FeedIterator<Product> iterator = container.GetItemQueryIterator<Product>(
    new QueryDefinition("SELECT * FROM c WHERE c.categoryId = 'electronics'"),
    requestOptions: new QueryRequestOptions
    {
        ConsistencyLevel = ConsistencyLevel.Eventual  // Relaxing to Eventual
    }
);

// =============================================================================
// 2. Change Feed Processor Setup
// =============================================================================

// The Change Feed Processor requires:
// 1. A monitored container (the container whose changes you want to track)
// 2. A lease container (stores checkpoints; partition key must be /id)
// 3. A delegate (your handler function)
// 4. A host/instance name

Container monitoredContainer = client.GetContainer("MyDatabase", "MyContainer");

// Create lease container (must have partition key /id)
Container leaseContainer = await client.GetDatabase("MyDatabase")
    .CreateContainerIfNotExistsAsync(
        id: "leases",
        partitionKeyPath: "/id"
    );

// Define the delegate -- this function processes each batch of changes
async Task HandleChangesAsync(
    ChangeFeedProcessorContext context,
    IReadOnlyCollection<Product> changes,
    CancellationToken cancellationToken)
{
    Console.WriteLine($"Change feed batch received for partition: {context.LeaseToken}");
    Console.WriteLine($"Number of changes: {changes.Count}");

    foreach (Product item in changes)
    {
        Console.WriteLine($"  Changed item: {item.Id}, Name: {item.Name}");
        // Process the change (e.g., update a materialized view, send notification)
    }
}

// Build and start the Change Feed Processor
ChangeFeedProcessor changeFeedProcessor = monitoredContainer
    .GetChangeFeedProcessorBuilder<Product>(
        processorName: "myProcessor",
        onChangesDelegate: HandleChangesAsync)
    .WithInstanceName("host-1")               // Unique name for this instance
    .WithLeaseContainer(leaseContainer)        // Lease container reference
    .WithStartTime(DateTime.UtcNow)           // Start from now (or DateTime.MinValue for beginning)
    .WithPollInterval(TimeSpan.FromSeconds(5)) // How often to check for changes
    .WithMaxItems(100)                         // Max items per batch
    .Build();

// Start processing
await changeFeedProcessor.StartAsync();
Console.WriteLine("Change feed processor started.");

// ... application runs ...

// Stop processing gracefully
await changeFeedProcessor.StopAsync();

// =============================================================================
// 3. Change Feed Estimator (Monitor Lag)
// =============================================================================

// The estimator tells you how far behind the processor is

ChangeFeedEstimator estimator = monitoredContainer
    .GetChangeFeedEstimator(
        processorName: "myProcessor",   // Must match the processor name
        leaseContainer: leaseContainer
    );

// Check the lag
FeedIterator<ChangeFeedProcessorState> estimatorIterator =
    estimator.GetCurrentStateIterator();

while (estimatorIterator.HasMoreResults)
{
    FeedResponse<ChangeFeedProcessorState> states =
        await estimatorIterator.ReadNextAsync();

    foreach (ChangeFeedProcessorState state in states)
    {
        Console.WriteLine(
            $"Partition: {state.LeaseToken}, Estimated lag: {state.EstimatedLag} items"
        );
    }
}

// =============================================================================
// 4. Change Feed -- Pull Model
// =============================================================================

// Pull model gives you explicit control over reading changes

// Create a feed iterator for a specific partition key range
FeedIterator<Product> pullIterator = container.GetChangeFeedIterator<Product>(
    ChangeFeedStartFrom.Beginning(),   // or .Now() or .Time(dateTime)
    ChangeFeedMode.Incremental         // Incremental or FullFidelity (preview)
);

while (pullIterator.HasMoreResults)
{
    FeedResponse<Product> pullResponse = await pullIterator.ReadNextAsync();

    if (pullResponse.StatusCode == HttpStatusCode.NotModified)
    {
        // No new changes; wait and retry
        Console.WriteLine("No new changes. Waiting...");
        await Task.Delay(TimeSpan.FromSeconds(5));
        continue;
    }

    foreach (Product item in pullResponse)
    {
        Console.WriteLine($"Pull model change: {item.Id}");
    }
}

// =============================================================================
// 5. Transactional Batch Operations
// =============================================================================

// Transactional batch operations execute as a single atomic transaction.
// ALL operations in a batch must target the SAME partition key.
// Either ALL operations succeed or ALL fail (no partial success).

PartitionKey batchPartitionKey = new PartitionKey("electronics");

Product item1 = new Product
{
    Id = "batch-001",
    CategoryId = "electronics",
    Name = "USB Cable",
    Price = 9.99m
};

Product item2 = new Product
{
    Id = "batch-002",
    CategoryId = "electronics",
    Name = "Phone Charger",
    Price = 19.99m
};

// Create a batch -- all items must share the same partition key
TransactionalBatch batch = container.CreateTransactionalBatch(batchPartitionKey)
    .CreateItem(item1)
    .CreateItem(item2)
    .ReadItem("product-001")
    .ReplaceItem("product-001", new Product
    {
        Id = "product-001",
        CategoryId = "electronics",
        Name = "Updated Headphones",
        Price = 59.99m
    })
    .DeleteItem("old-product");

// Execute the batch
TransactionalBatchResponse batchResponse = await batch.ExecuteAsync();

if (batchResponse.IsSuccessStatusCode)
{
    Console.WriteLine("Batch succeeded!");
    Console.WriteLine($"Total RU charge: {batchResponse.RequestCharge}");

    // Access individual operation results
    TransactionalBatchOperationResult<Product> result0 =
        batchResponse.GetOperationResultAtIndex<Product>(0);
    Console.WriteLine($"First item created: {result0.Resource.Name}");

    TransactionalBatchOperationResult<Product> result2 =
        batchResponse.GetOperationResultAtIndex<Product>(2);
    Console.WriteLine($"Read item: {result2.Resource.Name}");
}
else
{
    Console.WriteLine($"Batch failed! Status: {batchResponse.StatusCode}");
    // Find which operation failed
    for (int i = 0; i < batchResponse.Count; i++)
    {
        var operationResult = batchResponse[i];
        Console.WriteLine($"Operation {i}: {operationResult.StatusCode}");
    }
}

// =============================================================================
// 6. Bulk Operations
// =============================================================================

// Bulk mode is for high-throughput scenarios (e.g., data migration)
// It optimizes SDK internals for maximum throughput

CosmosClient bulkClient = new CosmosClient(
    "https://myaccount.documents.azure.com:443/",
    "mykey==",
    new CosmosClientOptions
    {
        AllowBulkExecution = true  // Enable bulk mode
    }
);

Container bulkContainer = bulkClient.GetContainer("MyDatabase", "MyContainer");

// Create a list of concurrent tasks
List<Task<ItemResponse<Product>>> concurrentTasks = new List<Task<ItemResponse<Product>>>();

for (int i = 0; i < 1000; i++)
{
    Product product = new Product
    {
        Id = $"bulk-{i}",
        CategoryId = $"category-{i % 10}",  // Distribute across partitions
        Name = $"Bulk Product {i}",
        Price = 10.00m + i
    };

    // Do NOT await each task individually -- add to list for parallel execution
    concurrentTasks.Add(
        bulkContainer.CreateItemAsync(product, new PartitionKey(product.CategoryId))
    );
}

// Wait for all operations to complete
ItemResponse<Product>[] responses = await Task.WhenAll(concurrentTasks);

double totalRUs = responses.Sum(r => r.RequestCharge);
Console.WriteLine($"Bulk insert complete. Total RUs: {totalRUs}");

// =============================================================================
// 7. Optimistic Concurrency with ETags
// =============================================================================

// ETags enable optimistic concurrency control.
// Each item has an ETag (_etag) that changes with every update.
// You can use If-Match to ensure no one else modified the item since you read it.

// Step 1: Read the item and capture the ETag
ItemResponse<Product> readResponse = await container.ReadItemAsync<Product>(
    "product-001",
    new PartitionKey("electronics")
);

Product product = readResponse.Resource;
string etag = readResponse.ETag;  // Capture the current ETag

// Step 2: Modify the item
product.Price = 54.99m;

// Step 3: Replace with If-Match condition (optimistic concurrency)
try
{
    ItemResponse<Product> replaceResponse = await container.ReplaceItemAsync(
        item: product,
        id: product.Id,
        partitionKey: new PartitionKey(product.CategoryId),
        requestOptions: new ItemRequestOptions
        {
            IfMatchEtag = etag  // Only replace if ETag matches (no one else modified it)
        }
    );
    Console.WriteLine("Replace succeeded -- item was not modified by another process.");
}
catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.PreconditionFailed)
{
    // 412 Precondition Failed: another process modified the item
    Console.WriteLine("Conflict detected! Item was modified by another process.");
    Console.WriteLine("Re-read the item and retry the operation.");

    // Typical pattern: re-read, re-apply changes, retry
}

// =============================================================================
// 8. Patch Operations (Partial Update)
// =============================================================================

// Patch allows partial updates without reading the full item first.
// Supported operations: Add, Set, Replace, Remove, Increment, Move

ItemResponse<Product> patchResponse = await container.PatchItemAsync<Product>(
    id: "product-001",
    partitionKey: new PartitionKey("electronics"),
    patchOperations: new[]
    {
        PatchOperation.Set("/price", 44.99),
        PatchOperation.Add("/tags/-", "on-sale"),       // Add to array
        PatchOperation.Remove("/description"),           // Remove a property
        PatchOperation.Increment("/viewCount", 1),       // Increment numeric value
        PatchOperation.Replace("/name", "Premium Headphones")
    }
);

Console.WriteLine($"Patch succeeded. RU charge: {patchResponse.RequestCharge}");

// Conditional patch with filter
ItemResponse<Product> conditionalPatch = await container.PatchItemAsync<Product>(
    id: "product-001",
    partitionKey: new PartitionKey("electronics"),
    patchOperations: new[]
    {
        PatchOperation.Set("/price", 39.99)
    },
    requestOptions: new PatchItemRequestOptions
    {
        FilterPredicate = "FROM c WHERE c.price > 40"  // Only patch if condition is met
    }
);

// =============================================================================
// 9. Stored Procedure Execution from .NET
// =============================================================================

// Execute a stored procedure from the .NET SDK
// Stored procedures run within a single partition key

Container spContainer = client.GetContainer("MyDatabase", "MyContainer");

// Execute stored procedure with parameters
dynamic[] spParams = new dynamic[]
{
    "product-001",    // First parameter
    "electronics"     // Second parameter
};

StoredProcedureExecuteResponse<string> spResponse =
    await spContainer.Scripts.ExecuteStoredProcedureAsync<string>(
        storedProcedureId: "createProduct",
        partitionKey: new PartitionKey("electronics"),
        parameters: spParams
    );

Console.WriteLine($"Stored procedure result: {spResponse.Resource}");
Console.WriteLine($"RU charge: {spResponse.RequestCharge}");

// =============================================================================
// 10. Reading Container Throughput
// =============================================================================

// Read current throughput settings
int? throughput = await container.ReadThroughputAsync();
Console.WriteLine($"Current throughput: {throughput} RU/s");

// Read detailed throughput properties (for autoscale)
ThroughputResponse throughputResponse = await container.ReadThroughputAsync(new RequestOptions());
if (throughputResponse.Resource.AutoscaleMaxThroughput.HasValue)
{
    Console.WriteLine($"Autoscale max: {throughputResponse.Resource.AutoscaleMaxThroughput} RU/s");
}

// Replace throughput
await container.ReplaceThroughputAsync(
    ThroughputProperties.CreateManualThroughput(800)
);
