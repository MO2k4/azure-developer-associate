// ============================================================================
// Azure Functions Triggers - C# Examples (Isolated Worker Model)
// AZ-204 Exam Reference
// ============================================================================

using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Net;

namespace AzureFunctions.Triggers;

// ============================================================================
// 1. HTTP Trigger with Route Parameters
// ============================================================================
// - Route parameters are defined in the Route property
// - AuthorizationLevel controls key-based access
// - Supports multiple HTTP methods

public class HttpTriggerExamples
{
    private readonly ILogger<HttpTriggerExamples> _logger;

    public HttpTriggerExamples(ILogger<HttpTriggerExamples> logger)
    {
        _logger = logger;
    }

    // Basic HTTP trigger with route parameter
    // URL: GET /api/products/123
    [Function("GetProduct")]
    public async Task<HttpResponseData> GetProduct(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "products/{id}")]
        HttpRequestData req,
        string id)
    {
        _logger.LogInformation("Getting product with ID: {ProductId}", id);

        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(new { Id = id, Name = "Sample Product" });
        return response;
    }

    // HTTP trigger with multiple route parameters and query string
    // URL: GET /api/categories/electronics/products?minPrice=10
    [Function("GetProductsByCategory")]
    public async Task<HttpResponseData> GetProductsByCategory(
        [HttpTrigger(AuthorizationLevel.Function, "get",
            Route = "categories/{category}/products")]
        HttpRequestData req,
        string category)
    {
        // Read query string parameters
        var queryParams = System.Web.HttpUtility.ParseQueryString(req.Url.Query);
        string? minPrice = queryParams["minPrice"];

        _logger.LogInformation(
            "Getting products in category: {Category}, minPrice: {MinPrice}",
            category, minPrice);

        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(new
        {
            Category = category,
            MinPrice = minPrice,
            Products = new[] { "Product1", "Product2" }
        });
        return response;
    }

    // HTTP trigger with POST and request body
    // URL: POST /api/products
    [Function("CreateProduct")]
    public async Task<HttpResponseData> CreateProduct(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "products")]
        HttpRequestData req)
    {
        // Read and deserialize the request body
        var product = await req.ReadFromJsonAsync<ProductRequest>();

        if (product == null || string.IsNullOrEmpty(product.Name))
        {
            var badResponse = req.CreateResponse(HttpStatusCode.BadRequest);
            await badResponse.WriteStringAsync("Product name is required.");
            return badResponse;
        }

        _logger.LogInformation("Creating product: {ProductName}", product.Name);

        var response = req.CreateResponse(HttpStatusCode.Created);
        await response.WriteAsJsonAsync(new { Id = Guid.NewGuid(), product.Name });
        return response;
    }

    // Anonymous authorization -- no key required
    // URL: GET /api/health
    [Function("HealthCheck")]
    public HttpResponseData HealthCheck(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "health")]
        HttpRequestData req)
    {
        var response = req.CreateResponse(HttpStatusCode.OK);
        response.WriteString("Healthy");
        return response;
    }
}

public record ProductRequest(string Name, decimal Price, string Category);


// ============================================================================
// 2. Timer Trigger with CRON Expression
// ============================================================================
// - Uses 6-field NCrontab format: {second} {minute} {hour} {day} {month} {day-of-week}
// - TimerInfo provides schedule status and IsPastDue flag
// - Requires AzureWebJobsStorage for timer coordination

public class TimerTriggerExamples
{
    private readonly ILogger<TimerTriggerExamples> _logger;

    public TimerTriggerExamples(ILogger<TimerTriggerExamples> logger)
    {
        _logger = logger;
    }

    // Runs every 5 minutes
    [Function("CleanupTimer")]
    public void CleanupTimer(
        [TimerTrigger("0 */5 * * * *")] TimerInfo timerInfo)
    {
        _logger.LogInformation("Cleanup function executed at: {Time}", DateTime.UtcNow);

        // Check if the timer is past due (e.g., function app was stopped)
        if (timerInfo.IsPastDue)
        {
            _logger.LogWarning("Timer is past due! Running catch-up execution.");
        }

        // Access schedule status
        if (timerInfo.ScheduleStatus is not null)
        {
            _logger.LogInformation(
                "Last run: {Last}, Next run: {Next}",
                timerInfo.ScheduleStatus.Last,
                timerInfo.ScheduleStatus.Next);
        }
    }

    // Runs every day at 9:00 AM UTC
    [Function("DailyReport")]
    public void DailyReport(
        [TimerTrigger("0 0 9 * * *")] TimerInfo timerInfo)
    {
        _logger.LogInformation("Daily report generation started at: {Time}", DateTime.UtcNow);
    }

    // Runs every Monday at 8:00 AM UTC (day-of-week: 1 = Monday)
    [Function("WeeklyDigest")]
    public void WeeklyDigest(
        [TimerTrigger("0 0 8 * * 1")] TimerInfo timerInfo)
    {
        _logger.LogInformation("Weekly digest started at: {Time}", DateTime.UtcNow);
    }

    // Runs on the 1st of every month at midnight
    [Function("MonthlyBilling")]
    public void MonthlyBilling(
        [TimerTrigger("0 0 0 1 * *")] TimerInfo timerInfo)
    {
        _logger.LogInformation("Monthly billing process started.");
    }
}


// ============================================================================
// 3. Blob Trigger
// ============================================================================
// - Fires when a blob is created or updated in the specified container
// - {name} is a binding expression that captures the blob name
// - Can bind to string, byte[], Stream, or BlobClient
// - Note: Blob trigger can have latency; use Event Grid trigger for near-real-time

public class BlobTriggerExamples
{
    private readonly ILogger<BlobTriggerExamples> _logger;

    public BlobTriggerExamples(ILogger<BlobTriggerExamples> logger)
    {
        _logger = logger;
    }

    // Triggered when a blob is added to the "uploads" container
    [Function("ProcessUploadedFile")]
    public void ProcessUploadedFile(
        [BlobTrigger("uploads/{name}", Connection = "AzureWebJobsStorage")]
        string content,
        string name)
    {
        _logger.LogInformation("Processing blob: {BlobName}", name);
        _logger.LogInformation("Blob content length: {Length}", content.Length);
    }

    // Triggered with blob metadata using BlobClient
    [Function("ProcessImage")]
    public async Task ProcessImage(
        [BlobTrigger("images/{name}", Connection = "AzureWebJobsStorage")]
        byte[] imageData,
        string name)
    {
        _logger.LogInformation(
            "Processing image: {Name}, Size: {Size} bytes",
            name, imageData.Length);

        // Process the image data (e.g., resize, thumbnail generation)
        await ProcessImageAsync(imageData);
    }

    // Triggered by blobs in a subfolder path
    [Function("ProcessCsvImport")]
    public void ProcessCsvImport(
        [BlobTrigger("imports/{year}/{month}/{name}.csv",
            Connection = "AzureWebJobsStorage")]
        string csvContent,
        string year,
        string month,
        string name)
    {
        _logger.LogInformation(
            "Processing CSV: {Name} from {Year}/{Month}",
            name, year, month);
    }

    private Task ProcessImageAsync(byte[] data) => Task.CompletedTask;
}


// ============================================================================
// 4. Queue Trigger
// ============================================================================
// - Fires when a message arrives in an Azure Storage Queue
// - Message is automatically deleted after successful processing
// - Failed messages go to {queue-name}-poison after maxDequeueCount retries
// - Can bind to string, byte[], POCO (auto-deserialized), QueueMessage

public class QueueTriggerExamples
{
    private readonly ILogger<QueueTriggerExamples> _logger;

    public QueueTriggerExamples(ILogger<QueueTriggerExamples> logger)
    {
        _logger = logger;
    }

    // Simple string message from queue
    [Function("ProcessQueueMessage")]
    public void ProcessQueueMessage(
        [QueueTrigger("order-queue", Connection = "AzureWebJobsStorage")]
        string message)
    {
        _logger.LogInformation("Queue message received: {Message}", message);
    }

    // Deserialize JSON message to a POCO
    [Function("ProcessOrder")]
    public void ProcessOrder(
        [QueueTrigger("orders", Connection = "AzureWebJobsStorage")]
        OrderMessage order)
    {
        _logger.LogInformation(
            "Processing order {OrderId} for customer {CustomerId}, Total: {Total}",
            order.OrderId, order.CustomerId, order.Total);

        // Process the order...
    }

    // Queue trigger with output to another queue (message forwarding)
    [Function("RouteMessage")]
    [QueueOutput("processed-queue", Connection = "AzureWebJobsStorage")]
    public string RouteMessage(
        [QueueTrigger("incoming-queue", Connection = "AzureWebJobsStorage")]
        string message)
    {
        _logger.LogInformation("Routing message: {Message}", message);
        // Return value is sent to the output queue
        return $"Processed: {message}";
    }
}

public record OrderMessage(string OrderId, string CustomerId, decimal Total, DateTime OrderDate);


// ============================================================================
// 5. Cosmos DB Trigger
// ============================================================================
// - Uses the Cosmos DB change feed to detect new and updated documents
// - Does NOT detect deletes (use soft-delete pattern if needed)
// - Requires a lease container to track change feed progress
// - Processes changes in order within a logical partition

public class CosmosDbTriggerExamples
{
    private readonly ILogger<CosmosDbTriggerExamples> _logger;

    public CosmosDbTriggerExamples(ILogger<CosmosDbTriggerExamples> logger)
    {
        _logger = logger;
    }

    // Triggered when documents are created or updated in Cosmos DB
    [Function("ProcessCosmosChanges")]
    public void ProcessCosmosChanges(
        [CosmosDBTrigger(
            databaseName: "ProductsDB",
            containerName: "Items",
            Connection = "CosmosDBConnection",
            LeaseContainerName = "leases",
            CreateLeaseContainerIfNotExists = true)]
        IReadOnlyList<ProductDocument> changes)
    {
        _logger.LogInformation("Cosmos DB change feed: {Count} documents changed", changes.Count);

        foreach (var doc in changes)
        {
            _logger.LogInformation(
                "Changed document: Id={Id}, Name={Name}",
                doc.Id, doc.Name);
        }
    }

    // Cosmos DB trigger with specific feed poll interval and start from beginning
    [Function("ProcessInventoryChanges")]
    public void ProcessInventoryChanges(
        [CosmosDBTrigger(
            databaseName: "InventoryDB",
            containerName: "Stock",
            Connection = "CosmosDBConnection",
            LeaseContainerName = "leases",
            LeaseContainerPrefix = "inventory-",
            MaxItemsPerInvocation = 50,
            StartFromBeginning = false)]
        IReadOnlyList<InventoryDocument> changes)
    {
        foreach (var item in changes)
        {
            if (item.Quantity < item.ReorderThreshold)
            {
                _logger.LogWarning(
                    "Low stock alert: {ProductId} has {Quantity} units",
                    item.ProductId, item.Quantity);
            }
        }
    }
}

public class ProductDocument
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Category { get; set; } = string.Empty;
}

public class InventoryDocument
{
    public string Id { get; set; } = string.Empty;
    public string ProductId { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public int ReorderThreshold { get; set; }
}
