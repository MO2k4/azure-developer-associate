// =============================================================================
// Azure Cosmos DB -- CRUD Operations with .NET SDK v3
// AZ-204 Exam Reference
// =============================================================================

using Microsoft.Azure.Cosmos;
using System.Net;

// =============================================================================
// 1. Creating CosmosClient (Singleton -- one per application lifetime)
// =============================================================================

// Option A: Connection string
CosmosClient client = new CosmosClient(
    "AccountEndpoint=https://myaccount.documents.azure.com:443/;AccountKey=mykey==;"
);

// Option B: Endpoint + key with options (preferred for configuration)
CosmosClient clientWithOptions = new CosmosClient(
    accountEndpoint: "https://myaccount.documents.azure.com:443/",
    authKeyOrResourceToken: "mykey==",
    clientOptions: new CosmosClientOptions
    {
        ApplicationRegion = Regions.WestUS2,           // Preferred region
        ConnectionMode = ConnectionMode.Direct,         // Direct (default) or Gateway
        ConsistencyLevel = ConsistencyLevel.Session,    // Override account consistency
        MaxRetryAttemptsOnRateLimitedRequests = 9,      // Retry on 429s
        MaxRetryWaitTimeOnRateLimitedRequests = TimeSpan.FromSeconds(30)
    }
);

// Option C: Using DefaultAzureCredential (Azure AD / Microsoft Entra ID)
// CosmosClient clientWithAAD = new CosmosClient(
//     "https://myaccount.documents.azure.com:443/",
//     new DefaultAzureCredential()
// );

// =============================================================================
// 2. Creating a Database
// =============================================================================

// CreateDatabaseIfNotExistsAsync -- idempotent, won't fail if database exists
Database database = await client.CreateDatabaseIfNotExistsAsync(
    id: "MyDatabase",
    throughput: 400  // Optional: shared throughput at database level
);

// Alternative: CreateDatabaseAsync (throws if database already exists)
// Database database = await client.CreateDatabaseAsync("MyDatabase");

// Get reference to existing database (no network call)
Database existingDb = client.GetDatabase("MyDatabase");

// =============================================================================
// 3. Creating a Container
// =============================================================================

// Create container with partition key
ContainerProperties containerProperties = new ContainerProperties
{
    Id = "MyContainer",
    PartitionKeyPath = "/categoryId",    // Partition key path
    DefaultTimeToLive = -1,              // Enable TTL without default expiration
    IndexingPolicy = new IndexingPolicy
    {
        IndexingMode = IndexingMode.Consistent,
        Automatic = true
    }
};

Container container = await database.CreateContainerIfNotExistsAsync(
    containerProperties,
    throughput: 400  // Dedicated throughput for this container
);

// Simple creation with just id and partition key
Container simpleContainer = await database.CreateContainerIfNotExistsAsync(
    id: "SimpleContainer",
    partitionKeyPath: "/partitionKey",
    throughput: 400
);

// Autoscale throughput
Container autoscaleContainer = await database.CreateContainerIfNotExistsAsync(
    containerProperties,
    throughputProperties: ThroughputProperties.CreateAutoscaleThroughput(
        maxThroughput: 4000  // Scales between 400 (10%) and 4000 RU/s
    )
);

// Get reference to existing container (no network call)
Container existingContainer = database.GetContainer("MyContainer");

// =============================================================================
// 4. Defining a Model Class
// =============================================================================

public class Product
{
    // "id" is required and must be unique within a logical partition
    [JsonProperty("id")]
    public string Id { get; set; }

    [JsonProperty("categoryId")]
    public string CategoryId { get; set; }    // This is the partition key

    [JsonProperty("name")]
    public string Name { get; set; }

    [JsonProperty("price")]
    public decimal Price { get; set; }

    [JsonProperty("description")]
    public string Description { get; set; }

    [JsonProperty("tags")]
    public List<string> Tags { get; set; }

    // TTL at item level (optional)
    [JsonProperty("ttl", NullValueHandling = NullValueHandling.Ignore)]
    public int? TimeToLive { get; set; }
}

// =============================================================================
// 5. CREATE -- Insert an Item
// =============================================================================

Product newProduct = new Product
{
    Id = "product-001",
    CategoryId = "electronics",
    Name = "Wireless Headphones",
    Price = 79.99m,
    Description = "Noise-canceling wireless headphones",
    Tags = new List<string> { "audio", "wireless", "bluetooth" }
};

// CreateItemAsync -- inserts a new item; throws 409 Conflict if id already exists
ItemResponse<Product> createResponse = await container.CreateItemAsync(
    item: newProduct,
    partitionKey: new PartitionKey(newProduct.CategoryId)
);

Console.WriteLine($"Created item. Status: {createResponse.StatusCode}");
Console.WriteLine($"Request charge: {createResponse.RequestCharge} RUs");
Console.WriteLine($"ETag: {createResponse.ETag}");

// =============================================================================
// 6. READ -- Point Read (Most Efficient Operation)
// =============================================================================

// Point read requires BOTH the item id AND the partition key
// This is the cheapest operation: ~1 RU for a 1 KB item
ItemResponse<Product> readResponse = await container.ReadItemAsync<Product>(
    id: "product-001",
    partitionKey: new PartitionKey("electronics")
);

Product readProduct = readResponse.Resource;
Console.WriteLine($"Read item: {readProduct.Name}");
Console.WriteLine($"Request charge: {readResponse.RequestCharge} RUs");

// Check status code
if (readResponse.StatusCode == HttpStatusCode.OK)
{
    Console.WriteLine("Item found successfully.");
}

// Handle not found
try
{
    ItemResponse<Product> notFoundResponse = await container.ReadItemAsync<Product>(
        "nonexistent-id",
        new PartitionKey("electronics")
    );
}
catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
{
    Console.WriteLine("Item not found (404).");
}

// =============================================================================
// 7. UPDATE -- Replace an Item
// =============================================================================

// Replace replaces the entire item (not a partial update)
readProduct.Price = 69.99m;
readProduct.Description = "Updated: Premium noise-canceling wireless headphones";

ItemResponse<Product> replaceResponse = await container.ReplaceItemAsync(
    item: readProduct,
    id: readProduct.Id,
    partitionKey: new PartitionKey(readProduct.CategoryId)
);

Console.WriteLine($"Replaced item. Status: {replaceResponse.StatusCode}");
Console.WriteLine($"Request charge: {replaceResponse.RequestCharge} RUs");

// =============================================================================
// 8. UPSERT -- Insert or Replace
// =============================================================================

// UpsertItemAsync: Creates the item if it doesn't exist, replaces it if it does
Product upsertProduct = new Product
{
    Id = "product-002",
    CategoryId = "electronics",
    Name = "Portable Speaker",
    Price = 49.99m,
    Description = "Waterproof portable Bluetooth speaker",
    Tags = new List<string> { "audio", "portable", "bluetooth" }
};

ItemResponse<Product> upsertResponse = await container.UpsertItemAsync(
    item: upsertProduct,
    partitionKey: new PartitionKey(upsertProduct.CategoryId)
);

// StatusCode will be 201 (Created) or 200 (OK/Replaced)
Console.WriteLine($"Upsert status: {upsertResponse.StatusCode}");

// =============================================================================
// 9. DELETE -- Remove an Item
// =============================================================================

// Delete requires both id and partition key
ItemResponse<Product> deleteResponse = await container.DeleteItemAsync<Product>(
    id: "product-002",
    partitionKey: new PartitionKey("electronics")
);

Console.WriteLine($"Deleted item. Status: {deleteResponse.StatusCode}");
Console.WriteLine($"Request charge: {deleteResponse.RequestCharge} RUs");

// =============================================================================
// 10. QUERY -- SQL-like Queries
// =============================================================================

// --- Single partition query (most efficient) ---
// Include partition key in the query or specify it in options
QueryDefinition query = new QueryDefinition(
    "SELECT * FROM c WHERE c.categoryId = @categoryId AND c.price < @maxPrice"
)
    .WithParameter("@categoryId", "electronics")
    .WithParameter("@maxPrice", 100.00);

FeedIterator<Product> feedIterator = container.GetItemQueryIterator<Product>(
    queryDefinition: query,
    requestOptions: new QueryRequestOptions
    {
        PartitionKey = new PartitionKey("electronics"),  // Single partition query
        MaxItemCount = 10  // Page size
    }
);

List<Product> results = new List<Product>();
double totalRUs = 0;

while (feedIterator.HasMoreResults)
{
    FeedResponse<Product> response = await feedIterator.ReadNextAsync();
    results.AddRange(response);
    totalRUs += response.RequestCharge;

    Console.WriteLine($"Page returned {response.Count} items, cost {response.RequestCharge} RUs");
}

Console.WriteLine($"Total results: {results.Count}, Total RUs: {totalRUs}");

// --- Cross-partition query (more expensive, no partition key specified) ---
QueryDefinition crossPartitionQuery = new QueryDefinition(
    "SELECT * FROM c WHERE c.price > @minPrice ORDER BY c.price DESC"
)
    .WithParameter("@minPrice", 50.00);

FeedIterator<Product> crossPartitionIterator = container.GetItemQueryIterator<Product>(
    queryDefinition: crossPartitionQuery,
    requestOptions: new QueryRequestOptions
    {
        // No PartitionKey specified -- this becomes a cross-partition query
        MaxConcurrency = -1  // Maximum parallelism for cross-partition queries
    }
);

// --- Query with aggregation ---
QueryDefinition aggregateQuery = new QueryDefinition(
    "SELECT VALUE COUNT(1) FROM c WHERE c.categoryId = @cat"
)
    .WithParameter("@cat", "electronics");

FeedIterator<int> countIterator = container.GetItemQueryIterator<int>(aggregateQuery);
while (countIterator.HasMoreResults)
{
    FeedResponse<int> countResponse = await countIterator.ReadNextAsync();
    foreach (int count in countResponse)
    {
        Console.WriteLine($"Count: {count}");
    }
}

// --- Query returning specific properties (projection) ---
QueryDefinition projectionQuery = new QueryDefinition(
    "SELECT c.id, c.name, c.price FROM c WHERE c.categoryId = 'electronics'"
);

// Use dynamic or a DTO class for projections
FeedIterator<dynamic> projectionIterator = container.GetItemQueryIterator<dynamic>(
    projectionQuery
);

// --- LINQ queries ---
using Microsoft.Azure.Cosmos.Linq;

IOrderedQueryable<Product> queryable = container.GetItemLinqQueryable<Product>();
var linqQuery = queryable
    .Where(p => p.CategoryId == "electronics" && p.Price < 100)
    .OrderBy(p => p.Name);

FeedIterator<Product> linqIterator = linqQuery.ToFeedIterator();
while (linqIterator.HasMoreResults)
{
    FeedResponse<Product> page = await linqIterator.ReadNextAsync();
    foreach (Product p in page)
    {
        Console.WriteLine($"LINQ result: {p.Name} - ${p.Price}");
    }
}

// =============================================================================
// 11. Reading the Response Headers (RU Charge)
// =============================================================================

// Every operation returns the RU charge in the response
ItemResponse<Product> resp = await container.ReadItemAsync<Product>(
    "product-001",
    new PartitionKey("electronics")
);

double ruCharge = resp.RequestCharge;            // RU cost of this operation
HttpStatusCode statusCode = resp.StatusCode;     // HTTP status code
string etag = resp.ETag;                         // For optimistic concurrency
string activityId = resp.ActivityId;             // For troubleshooting with support

// =============================================================================
// 12. Cleanup
// =============================================================================

// Delete the database (and all containers/items within it)
await database.DeleteAsync();

// Dispose the client when the application shuts down
client.Dispose();
