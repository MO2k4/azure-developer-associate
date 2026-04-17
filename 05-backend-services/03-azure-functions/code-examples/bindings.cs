// ============================================================================
// Azure Functions Bindings - C# Examples (Isolated Worker Model)
// AZ-204 Exam Reference
// ============================================================================

using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Net;

namespace AzureFunctions.Bindings;

// ============================================================================
// 1. Input Binding to Cosmos DB
// ============================================================================
// - Read a single document by ID and partition key
// - Run a SQL query to retrieve multiple documents
// - Binding expressions {id} resolve from route parameters or trigger data

public class CosmosDbInputExamples
{
    private readonly ILogger<CosmosDbInputExamples> _logger;

    public CosmosDbInputExamples(ILogger<CosmosDbInputExamples> logger)
    {
        _logger = logger;
    }

    // Read a single Cosmos DB document by ID from an HTTP route parameter
    // URL: GET /api/products/abc-123
    [Function("GetProductById")]
    public async Task<HttpResponseData> GetProductById(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "products/{id}")]
        HttpRequestData req,
        [CosmosDBInput(
            databaseName: "ProductsDB",
            containerName: "Items",
            Connection = "CosmosDBConnection",
            Id = "{id}",
            PartitionKey = "{id}")]
        ProductDocument? product)
    {
        if (product == null)
        {
            var notFound = req.CreateResponse(HttpStatusCode.NotFound);
            await notFound.WriteStringAsync("Product not found.");
            return notFound;
        }

        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(product);
        return response;
    }

    // Read multiple documents using a SQL query with a parameter from route
    // URL: GET /api/products/category/electronics
    [Function("GetProductsByCategory")]
    public async Task<HttpResponseData> GetProductsByCategory(
        [HttpTrigger(AuthorizationLevel.Function, "get",
            Route = "products/category/{category}")]
        HttpRequestData req,
        [CosmosDBInput(
            databaseName: "ProductsDB",
            containerName: "Items",
            Connection = "CosmosDBConnection",
            SqlQuery = "SELECT * FROM c WHERE c.category = {category}")]
        IEnumerable<ProductDocument> products)
    {
        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(products);
        return response;
    }

    // Queue trigger with Cosmos DB input binding
    // The queue message contains the document ID
    [Function("EnrichOrderWithProduct")]
    public void EnrichOrderWithProduct(
        [QueueTrigger("order-items", Connection = "AzureWebJobsStorage")]
        OrderItemMessage orderItem,
        [CosmosDBInput(
            databaseName: "ProductsDB",
            containerName: "Items",
            Connection = "CosmosDBConnection",
            Id = "{ProductId}",
            PartitionKey = "{ProductId}")]
        ProductDocument? product)
    {
        if (product != null)
        {
            _logger.LogInformation(
                "Order {OrderId}: Product {Name} costs {Price}",
                orderItem.OrderId, product.Name, product.Price);
        }
    }
}


// ============================================================================
// 2. Input Binding to Blob Storage
// ============================================================================
// - Read blob content as string, byte[], Stream, or BlobClient
// - Binding expressions can reference trigger data, route params, app settings

public class BlobInputExamples
{
    private readonly ILogger<BlobInputExamples> _logger;

    public BlobInputExamples(ILogger<BlobInputExamples> logger)
    {
        _logger = logger;
    }

    // Read a blob using a route parameter
    // URL: GET /api/files/report.txt
    [Function("GetFileContent")]
    public async Task<HttpResponseData> GetFileContent(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "files/{filename}")]
        HttpRequestData req,
        [BlobInput("documents/{filename}", Connection = "AzureWebJobsStorage")]
        string? content,
        string filename)
    {
        if (content == null)
        {
            var notFound = req.CreateResponse(HttpStatusCode.NotFound);
            await notFound.WriteStringAsync($"File '{filename}' not found.");
            return notFound;
        }

        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteStringAsync(content);
        return response;
    }

    // Queue trigger reads a blob using the queue message as the blob name
    // Queue message: "invoice-2024-001.pdf"
    [Function("ProcessInvoiceBlob")]
    public void ProcessInvoiceBlob(
        [QueueTrigger("invoice-queue", Connection = "AzureWebJobsStorage")]
        string blobName,
        [BlobInput("invoices/{queueTrigger}", Connection = "AzureWebJobsStorage")]
        byte[]? blobContent)
    {
        if (blobContent != null)
        {
            _logger.LogInformation(
                "Processing invoice blob: {Name}, Size: {Size} bytes",
                blobName, blobContent.Length);
        }
    }

    // Read a blob with a path built from multiple binding expressions
    [Function("GetDailyReport")]
    public async Task<HttpResponseData> GetDailyReport(
        [HttpTrigger(AuthorizationLevel.Function, "get",
            Route = "reports/{year}/{month}/{day}")]
        HttpRequestData req,
        [BlobInput("reports/{year}/{month}/{day}/summary.json",
            Connection = "AzureWebJobsStorage")]
        string? reportContent,
        string year, string month, string day)
    {
        if (reportContent == null)
        {
            return req.CreateResponse(HttpStatusCode.NotFound);
        }

        var response = req.CreateResponse(HttpStatusCode.OK);
        response.Headers.Add("Content-Type", "application/json");
        await response.WriteStringAsync(reportContent);
        return response;
    }
}


// ============================================================================
// 3. Output Binding to Queue
// ============================================================================
// - Send messages to Azure Storage Queue
// - Return value acts as the output binding (single output)
// - For multiple outputs, use a custom return type

public class QueueOutputExamples
{
    private readonly ILogger<QueueOutputExamples> _logger;

    public QueueOutputExamples(ILogger<QueueOutputExamples> logger)
    {
        _logger = logger;
    }

    // Simple queue output using return value
    // The return value is serialized and sent to the queue
    [Function("EnqueueOrder")]
    [QueueOutput("order-processing", Connection = "AzureWebJobsStorage")]
    public async Task<OrderMessage> EnqueueOrder(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "orders")]
        HttpRequestData req)
    {
        var order = await req.ReadFromJsonAsync<OrderMessage>();

        _logger.LogInformation("Enqueueing order: {OrderId}", order?.OrderId);

        // The returned object is serialized to JSON and placed on the queue
        return order ?? throw new ArgumentNullException(nameof(order));
    }

    // Queue trigger that writes to an output queue
    [Function("ProcessAndForward")]
    [QueueOutput("processed-orders", Connection = "AzureWebJobsStorage")]
    public ProcessedOrder ProcessAndForward(
        [QueueTrigger("raw-orders", Connection = "AzureWebJobsStorage")]
        OrderMessage order)
    {
        _logger.LogInformation("Processing order: {OrderId}", order.OrderId);

        return new ProcessedOrder(
            order.OrderId,
            order.Total * 1.1m, // Add tax
            DateTime.UtcNow);
    }
}


// ============================================================================
// 4. Output Binding to Multiple Outputs
// ============================================================================
// - In the isolated worker model, use a class with multiple output properties
// - Each property has its own output binding attribute
// - HttpResponseData is the return for HTTP response (no attribute needed)

public class MultipleOutputExamples
{
    private readonly ILogger<MultipleOutputExamples> _logger;

    public MultipleOutputExamples(ILogger<MultipleOutputExamples> logger)
    {
        _logger = logger;
    }

    // HTTP trigger that writes to both a queue and Cosmos DB
    [Function("CreateOrderMultiOutput")]
    public async Task<CreateOrderOutput> CreateOrder(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "orders/create")]
        HttpRequestData req)
    {
        var order = await req.ReadFromJsonAsync<OrderMessage>();

        _logger.LogInformation("Creating order with multiple outputs: {OrderId}",
            order?.OrderId);

        var httpResponse = req.CreateResponse(HttpStatusCode.Created);
        await httpResponse.WriteAsJsonAsync(new { order?.OrderId, Status = "Created" });

        return new CreateOrderOutput
        {
            HttpResponse = httpResponse,
            QueueMessage = order!,
            CosmosDocument = new OrderDocument
            {
                Id = order.OrderId,
                CustomerId = order.CustomerId,
                Total = order.Total,
                Status = "Pending",
                CreatedAt = DateTime.UtcNow
            }
        };
    }

    // HTTP trigger that writes to a queue and a blob
    [Function("UploadAndNotify")]
    public async Task<UploadAndNotifyOutput> UploadAndNotify(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "upload")]
        HttpRequestData req)
    {
        var body = await req.ReadAsStringAsync();
        var blobName = $"{Guid.NewGuid()}.txt";

        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(new { BlobName = blobName, Status = "Uploaded" });

        return new UploadAndNotifyOutput
        {
            HttpResponse = response,
            BlobContent = body ?? string.Empty,
            QueueMessage = $"New file uploaded: {blobName}"
        };
    }
}

// Multi-output class: each property maps to an output binding
public class CreateOrderOutput
{
    public HttpResponseData HttpResponse { get; set; } = null!;

    [QueueOutput("order-notifications", Connection = "AzureWebJobsStorage")]
    public OrderMessage QueueMessage { get; set; } = null!;

    [CosmosDBOutput("OrdersDB", "Orders", Connection = "CosmosDBConnection")]
    public OrderDocument CosmosDocument { get; set; } = null!;
}

public class UploadAndNotifyOutput
{
    public HttpResponseData HttpResponse { get; set; } = null!;

    // {rand-guid} generates a unique blob name at runtime
    [BlobOutput("uploads/{rand-guid}.txt", Connection = "AzureWebJobsStorage")]
    public string BlobContent { get; set; } = string.Empty;

    [QueueOutput("upload-notifications", Connection = "AzureWebJobsStorage")]
    public string QueueMessage { get; set; } = string.Empty;
}


// ============================================================================
// 5. Binding Expressions
// ============================================================================
// - {paramName}      -- Route parameters or trigger data
// - {queueTrigger}   -- Content of the queue message (for queue triggers)
// - {rand-guid}      -- Random GUID generated at invocation time
// - {DateTime}       -- Current UTC date/time
// - %AppSettingName% -- Resolved from application settings / environment variables

public class BindingExpressionExamples
{
    private readonly ILogger<BindingExpressionExamples> _logger;

    public BindingExpressionExamples(ILogger<BindingExpressionExamples> logger)
    {
        _logger = logger;
    }

    // App setting binding expression: %ContainerName% is resolved from config
    // App setting "ContainerName" = "my-container"
    [Function("ReadFromConfiguredContainer")]
    public void ReadFromConfiguredContainer(
        [QueueTrigger("blob-requests", Connection = "AzureWebJobsStorage")]
        string blobName,
        [BlobInput("%ContainerName%/{queueTrigger}",
            Connection = "AzureWebJobsStorage")]
        string? content)
    {
        _logger.LogInformation("Blob content from configured container: {Length}",
            content?.Length);
    }

    // rand-guid expression for unique output blob names
    [Function("GenerateReport")]
    [BlobOutput("reports/{rand-guid}.json", Connection = "AzureWebJobsStorage")]
    public string GenerateReport(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "reports/generate")]
        HttpRequestData req)
    {
        var report = new { GeneratedAt = DateTime.UtcNow, Data = "Report content" };
        return System.Text.Json.JsonSerializer.Serialize(report);
    }

    // DateTime expression in blob path
    [Function("DailyArchive")]
    [BlobOutput("archives/{DateTime:yyyy}/{DateTime:MM}/{DateTime:dd}/{rand-guid}.json",
        Connection = "AzureWebJobsStorage")]
    public string DailyArchive(
        [QueueTrigger("archive-queue", Connection = "AzureWebJobsStorage")]
        string message)
    {
        return message;
    }
}


// ============================================================================
// Shared Models
// ============================================================================

public record OrderMessage(string OrderId, string CustomerId, decimal Total);

public record OrderItemMessage(string OrderId, string ProductId, int Quantity);

public record ProcessedOrder(string OrderId, decimal TotalWithTax, DateTime ProcessedAt);

public class ProductDocument
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Category { get; set; } = string.Empty;
}

public class OrderDocument
{
    public string Id { get; set; } = string.Empty;
    public string CustomerId { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
