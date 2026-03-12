# Azure Functions - Hands-On Lab Exercises

## Prerequisites

- Azure subscription (free tier works)
- Azure CLI installed (`az --version`)
- Azure Functions Core Tools v4 (`func --version`)
- .NET 8 SDK
- Visual Studio Code with Azure Functions extension (optional)
- Azurite local storage emulator (optional, for local development)

---

## Lab 1: Create an HTTP-Triggered Function with Input/Output Bindings

### Objective

Create an HTTP-triggered Azure Function that reads a product from Cosmos DB (input binding) and writes an audit log to a Storage Queue (output binding).

### Step 1: Create the Azure Resources

```bash
# Set variables
RESOURCE_GROUP="az204-functions-lab"
LOCATION="eastus"
STORAGE_ACCOUNT="az204funcstorage$RANDOM"
COSMOS_ACCOUNT="az204-cosmos-$RANDOM"
FUNCTION_APP="az204-func-app-$RANDOM"

# Create resource group
az group create --name $RESOURCE_GROUP --location $LOCATION

# Create storage account
az storage account create \
  --name $STORAGE_ACCOUNT \
  --resource-group $RESOURCE_GROUP \
  --location $LOCATION \
  --sku Standard_LRS

# Create Cosmos DB account and database
az cosmosdb create \
  --name $COSMOS_ACCOUNT \
  --resource-group $RESOURCE_GROUP \
  --locations regionName=$LOCATION

az cosmosdb sql database create \
  --account-name $COSMOS_ACCOUNT \
  --resource-group $RESOURCE_GROUP \
  --name ProductsDB

az cosmosdb sql container create \
  --account-name $COSMOS_ACCOUNT \
  --resource-group $RESOURCE_GROUP \
  --database-name ProductsDB \
  --name Items \
  --partition-key-path "/id"

# Get the Cosmos DB connection string
COSMOS_CONNECTION=$(az cosmosdb keys list \
  --name $COSMOS_ACCOUNT \
  --resource-group $RESOURCE_GROUP \
  --type connection-strings \
  --query "connectionStrings[0].connectionString" -o tsv)
```

### Step 2: Create the Function Project Locally

```bash
# Create a new function project (isolated worker model)
mkdir az204-functions-lab && cd az204-functions-lab
func init --worker-runtime dotnet-isolated --target-framework net8.0

# Add required NuGet packages
dotnet add package Microsoft.Azure.Functions.Worker.Extensions.Http
dotnet add package Microsoft.Azure.Functions.Worker.Extensions.CosmosDB
dotnet add package Microsoft.Azure.Functions.Worker.Extensions.Storage.Queues
```

### Step 3: Create the Function Code

Create a file called `ProductFunctions.cs`:

```csharp
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Net;

namespace Az204FunctionsLab;

// Multi-output return type
public class GetProductOutput
{
    public HttpResponseData HttpResponse { get; set; } = null!;

    [QueueOutput("audit-log", Connection = "AzureWebJobsStorage")]
    public string? AuditMessage { get; set; }
}

public class ProductFunctions
{
    private readonly ILogger<ProductFunctions> _logger;

    public ProductFunctions(ILogger<ProductFunctions> logger)
    {
        _logger = logger;
    }

    [Function("GetProduct")]
    public async Task<GetProductOutput> GetProduct(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "products/{id}")]
        HttpRequestData req,
        [CosmosDBInput(
            databaseName: "ProductsDB",
            containerName: "Items",
            Connection = "CosmosDBConnection",
            Id = "{id}",
            PartitionKey = "{id}")]
        Product? product,
        string id)
    {
        _logger.LogInformation("Getting product: {Id}", id);

        if (product == null)
        {
            var notFound = req.CreateResponse(HttpStatusCode.NotFound);
            return new GetProductOutput { HttpResponse = notFound };
        }

        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(product);

        return new GetProductOutput
        {
            HttpResponse = response,
            AuditMessage = $"Product {id} accessed at {DateTime.UtcNow:O}"
        };
    }
}

public class Product
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Category { get; set; } = string.Empty;
}
```

### Step 4: Configure Local Settings

Update `local.settings.json`:

```json
{
  "IsEncrypted": false,
  "Values": {
    "AzureWebJobsStorage": "UseDevelopmentStorage=true",
    "FUNCTIONS_WORKER_RUNTIME": "dotnet-isolated",
    "CosmosDBConnection": "<YOUR_COSMOS_CONNECTION_STRING>"
  }
}
```

### Step 5: Test Locally

```bash
# Start the function locally
func start

# In another terminal, test the endpoint
curl http://localhost:7071/api/products/test-product-1
```

### Step 6: Deploy to Azure

```bash
# Create the Function App in Azure
az functionapp create \
  --name $FUNCTION_APP \
  --resource-group $RESOURCE_GROUP \
  --storage-account $STORAGE_ACCOUNT \
  --consumption-plan-location $LOCATION \
  --runtime dotnet-isolated \
  --runtime-version 8 \
  --functions-version 4

# Set the Cosmos DB connection string as an app setting
az functionapp config appsettings set \
  --name $FUNCTION_APP \
  --resource-group $RESOURCE_GROUP \
  --settings "CosmosDBConnection=$COSMOS_CONNECTION"

# Deploy the function
func azure functionapp publish $FUNCTION_APP

# Test the deployed function
FUNC_URL=$(az functionapp function show \
  --name $FUNCTION_APP \
  --resource-group $RESOURCE_GROUP \
  --function-name GetProduct \
  --query "invokeUrlTemplate" -o tsv)

echo "Function URL: $FUNC_URL"
```

### Step 7: Verify

1. Insert a test document into Cosmos DB using the Azure Portal Data Explorer
2. Call the function endpoint with the document ID
3. Check the `audit-log` queue in the storage account for the audit message

### Cleanup

```bash
az group delete --name $RESOURCE_GROUP --yes --no-wait
```

---

## Lab 2: Implement a Timer Trigger That Processes Queue Messages

### Objective

Create two functions: (1) an HTTP trigger that adds work items to a queue, and (2) a timer trigger that runs every 2 minutes, reads pending items from a table, and processes them.

### Step 1: Create the Project

```bash
mkdir az204-timer-lab && cd az204-timer-lab
func init --worker-runtime dotnet-isolated --target-framework net8.0

dotnet add package Microsoft.Azure.Functions.Worker.Extensions.Http
dotnet add package Microsoft.Azure.Functions.Worker.Extensions.Storage.Queues
dotnet add package Microsoft.Azure.Functions.Worker.Extensions.Timer
dotnet add package Azure.Data.Tables
```

### Step 2: Create the HTTP Function to Enqueue Work Items

Create `EnqueueFunction.cs`:

```csharp
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Net;

namespace Az204TimerLab;

public class EnqueueOutput
{
    public HttpResponseData HttpResponse { get; set; } = null!;

    [QueueOutput("work-items", Connection = "AzureWebJobsStorage")]
    public WorkItem? QueueMessage { get; set; }
}

public class EnqueueFunction
{
    private readonly ILogger<EnqueueFunction> _logger;

    public EnqueueFunction(ILogger<EnqueueFunction> logger)
    {
        _logger = logger;
    }

    [Function("EnqueueWorkItem")]
    public async Task<EnqueueOutput> EnqueueWorkItem(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "work")]
        HttpRequestData req)
    {
        var item = await req.ReadFromJsonAsync<WorkItem>();

        if (item == null)
        {
            var bad = req.CreateResponse(HttpStatusCode.BadRequest);
            return new EnqueueOutput { HttpResponse = bad };
        }

        item.Id = Guid.NewGuid().ToString();
        item.CreatedAt = DateTime.UtcNow;

        _logger.LogInformation("Enqueueing work item: {Id}", item.Id);

        var response = req.CreateResponse(HttpStatusCode.Accepted);
        await response.WriteAsJsonAsync(item);

        return new EnqueueOutput
        {
            HttpResponse = response,
            QueueMessage = item
        };
    }
}

public class WorkItem
{
    public string Id { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Priority { get; set; } = "Normal";
    public DateTime CreatedAt { get; set; }
}
```

### Step 3: Create the Timer Function

Create `TimerProcessorFunction.cs`:

```csharp
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace Az204TimerLab;

public class TimerProcessorFunction
{
    private readonly ILogger<TimerProcessorFunction> _logger;

    public TimerProcessorFunction(ILogger<TimerProcessorFunction> logger)
    {
        _logger = logger;
    }

    // Runs every 2 minutes
    [Function("ProcessWorkItemsTimer")]
    public void Run(
        [TimerTrigger("0 */2 * * * *")] TimerInfo timerInfo)
    {
        _logger.LogInformation(
            "Timer triggered at: {Time}", DateTime.UtcNow);

        if (timerInfo.IsPastDue)
        {
            _logger.LogWarning("Timer is past due.");
        }

        if (timerInfo.ScheduleStatus is not null)
        {
            _logger.LogInformation(
                "Next scheduled run: {Next}",
                timerInfo.ScheduleStatus.Next);
        }

        // In a real scenario, this timer could:
        // - Read items from a table and batch process them
        // - Check for stale queue messages
        // - Generate periodic reports
        _logger.LogInformation("Processing batch of work items...");
    }
}
```

### Step 4: Create the Queue Processor Function

Create `QueueProcessorFunction.cs`:

```csharp
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace Az204TimerLab;

public class QueueProcessorFunction
{
    private readonly ILogger<QueueProcessorFunction> _logger;

    public QueueProcessorFunction(ILogger<QueueProcessorFunction> logger)
    {
        _logger = logger;
    }

    [Function("ProcessWorkItem")]
    public void ProcessWorkItem(
        [QueueTrigger("work-items", Connection = "AzureWebJobsStorage")]
        WorkItem item)
    {
        _logger.LogInformation(
            "Processing work item: {Id}, Description: {Description}, Priority: {Priority}",
            item.Id, item.Description, item.Priority);

        // Simulate processing time
        Thread.Sleep(1000);

        _logger.LogInformation("Work item {Id} processed successfully.", item.Id);
    }
}
```

### Step 5: Configure and Test

```json
// local.settings.json
{
  "IsEncrypted": false,
  "Values": {
    "AzureWebJobsStorage": "UseDevelopmentStorage=true",
    "FUNCTIONS_WORKER_RUNTIME": "dotnet-isolated"
  }
}
```

```bash
# Start Azurite (if using local development)
azurite --silent &

# Start the function app
func start

# Submit work items via HTTP
curl -X POST http://localhost:7071/api/work \
  -H "Content-Type: application/json" \
  -d '{"description": "Process report A", "priority": "High"}'

curl -X POST http://localhost:7071/api/work \
  -H "Content-Type: application/json" \
  -d '{"description": "Send notifications", "priority": "Normal"}'

# Watch the logs -- the queue processor processes items immediately
# The timer function runs every 2 minutes (visible in logs)
```

### Step 6: Deploy to Azure

```bash
RESOURCE_GROUP="az204-timer-lab"
LOCATION="eastus"
STORAGE_ACCOUNT="az204timerstorage$RANDOM"
FUNCTION_APP="az204-timer-app-$RANDOM"

az group create --name $RESOURCE_GROUP --location $LOCATION

az storage account create \
  --name $STORAGE_ACCOUNT \
  --resource-group $RESOURCE_GROUP \
  --location $LOCATION \
  --sku Standard_LRS

az functionapp create \
  --name $FUNCTION_APP \
  --resource-group $RESOURCE_GROUP \
  --storage-account $STORAGE_ACCOUNT \
  --consumption-plan-location $LOCATION \
  --runtime dotnet-isolated \
  --runtime-version 8 \
  --functions-version 4

func azure functionapp publish $FUNCTION_APP
```

### Cleanup

```bash
az group delete --name $RESOURCE_GROUP --yes --no-wait
```

---

## Lab 3: Build a Durable Function Orchestration

### Objective

Build a Durable Functions orchestration that implements the function chaining pattern. The workflow: validate an order, check inventory, charge payment, and send confirmation.

### Step 1: Create the Project

```bash
mkdir az204-durable-lab && cd az204-durable-lab
func init --worker-runtime dotnet-isolated --target-framework net8.0

dotnet add package Microsoft.Azure.Functions.Worker.Extensions.Http
dotnet add package Microsoft.Azure.Functions.Worker.Extensions.DurableTask
```

### Step 2: Create the Orchestrator

Create `OrderOrchestrator.cs`:

```csharp
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;
using Microsoft.Extensions.Logging;

namespace Az204DurableLab;

public class OrderOrchestrator
{
    [Function("OrderWorkflow")]
    public static async Task<OrderResult> RunOrchestrator(
        [OrchestrationTrigger] TaskOrchestrationContext context)
    {
        ILogger logger = context.CreateReplaySafeLogger<OrderOrchestrator>();
        var order = context.GetInput<OrderRequest>()!;

        logger.LogInformation("Starting order workflow for {OrderId}", order.OrderId);

        // Step 1: Validate the order
        var isValid = await context.CallActivityAsync<bool>(
            "ValidateOrder", order);

        if (!isValid)
        {
            return new OrderResult(order.OrderId, "Failed", "Validation failed");
        }

        // Step 2: Check inventory
        var inventoryOk = await context.CallActivityAsync<bool>(
            "CheckInventory", order);

        if (!inventoryOk)
        {
            return new OrderResult(order.OrderId, "Failed", "Out of stock");
        }

        // Step 3: Charge payment
        var paymentId = await context.CallActivityAsync<string>(
            "ChargePayment", order);

        // Step 4: Send confirmation
        await context.CallActivityAsync(
            "SendConfirmation",
            new ConfirmationRequest(order.OrderId, order.Email, paymentId));

        return new OrderResult(order.OrderId, "Completed", paymentId);
    }
}
```

### Step 3: Create the Activity Functions

Create `OrderActivities.cs`:

```csharp
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace Az204DurableLab;

public class OrderActivities
{
    [Function("ValidateOrder")]
    public static bool ValidateOrder(
        [ActivityTrigger] OrderRequest order, FunctionContext context)
    {
        var logger = context.GetLogger("ValidateOrder");
        logger.LogInformation("Validating order {OrderId}", order.OrderId);

        // Validate order has items and positive total
        bool isValid = order.Items.Count > 0 && order.Total > 0;
        logger.LogInformation("Order {OrderId} validation: {Result}",
            order.OrderId, isValid ? "Passed" : "Failed");

        return isValid;
    }

    [Function("CheckInventory")]
    public static bool CheckInventory(
        [ActivityTrigger] OrderRequest order, FunctionContext context)
    {
        var logger = context.GetLogger("CheckInventory");
        logger.LogInformation("Checking inventory for order {OrderId}", order.OrderId);

        // Simulate inventory check (always available for this lab)
        return true;
    }

    [Function("ChargePayment")]
    public static string ChargePayment(
        [ActivityTrigger] OrderRequest order, FunctionContext context)
    {
        var logger = context.GetLogger("ChargePayment");
        logger.LogInformation(
            "Charging {Total} for order {OrderId}",
            order.Total, order.OrderId);

        // Simulate payment -- return a transaction ID
        return $"TXN-{Guid.NewGuid():N}"[..16];
    }

    [Function("SendConfirmation")]
    public static void SendConfirmation(
        [ActivityTrigger] ConfirmationRequest request, FunctionContext context)
    {
        var logger = context.GetLogger("SendConfirmation");
        logger.LogInformation(
            "Sending confirmation for order {OrderId} to {Email}. Payment: {PaymentId}",
            request.OrderId, request.Email, request.PaymentId);
    }
}
```

### Step 4: Create the HTTP Starter (Client Function)

Create `HttpStarter.cs`:

```csharp
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.DurableTask.Client;
using Microsoft.Extensions.Logging;
using System.Net;

namespace Az204DurableLab;

public class HttpStarter
{
    [Function("StartOrderWorkflow")]
    public static async Task<HttpResponseData> StartOrderWorkflow(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "orders")]
        HttpRequestData req,
        [DurableClient] DurableTaskClient client,
        FunctionContext context)
    {
        var logger = context.GetLogger("HttpStarter");
        var order = await req.ReadFromJsonAsync<OrderRequest>();

        if (order == null)
        {
            return req.CreateResponse(HttpStatusCode.BadRequest);
        }

        // Start the orchestration
        string instanceId = await client.ScheduleNewOrchestrationInstanceAsync(
            "OrderWorkflow", order);

        logger.LogInformation("Started orchestration: {InstanceId}", instanceId);

        // Return status URLs for the client to poll
        return await client.CreateCheckStatusResponseAsync(req, instanceId);
    }

    [Function("GetOrderStatus")]
    public static async Task<HttpResponseData> GetOrderStatus(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get",
            Route = "orders/{instanceId}")]
        HttpRequestData req,
        [DurableClient] DurableTaskClient client,
        string instanceId)
    {
        var metadata = await client.GetInstanceAsync(instanceId);

        if (metadata == null)
        {
            return req.CreateResponse(HttpStatusCode.NotFound);
        }

        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(new
        {
            metadata.InstanceId,
            RuntimeStatus = metadata.RuntimeStatus.ToString(),
            metadata.CreatedAt,
            metadata.LastUpdatedAt,
            Output = metadata.SerializedOutput
        });

        return response;
    }
}
```

### Step 5: Create the Models

Create `Models.cs`:

```csharp
namespace Az204DurableLab;

public record OrderRequest(
    string OrderId,
    string Email,
    decimal Total,
    List<OrderItem> Items);

public record OrderItem(string ProductId, int Quantity, decimal UnitPrice);

public record OrderResult(string OrderId, string Status, string Details);

public record ConfirmationRequest(string OrderId, string Email, string PaymentId);
```

### Step 6: Test Locally

```bash
# Start the function app
func start

# Start an orchestration
curl -X POST http://localhost:7071/api/orders \
  -H "Content-Type: application/json" \
  -d '{
    "orderId": "ORD-001",
    "email": "test@example.com",
    "total": 99.99,
    "items": [
      {"productId": "PROD-1", "quantity": 2, "unitPrice": 49.99}
    ]
  }'

# The response includes status query URLs. Copy the statusQueryGetUri and call it:
# GET http://localhost:7071/runtime/webhooks/durableTask/instances/<instanceId>

# Or use the custom status endpoint:
curl http://localhost:7071/api/orders/<instanceId>
```

### Expected Response from Start

```json
{
  "id": "<instance-id>",
  "statusQueryGetUri": "http://localhost:7071/runtime/webhooks/durableTask/instances/<id>",
  "sendEventPostUri": "http://localhost:7071/runtime/webhooks/durableTask/instances/<id>/raiseEvent/{eventName}",
  "terminatePostUri": "http://localhost:7071/runtime/webhooks/durableTask/instances/<id>/terminate",
  "purgeHistoryDeleteUri": "http://localhost:7071/runtime/webhooks/durableTask/instances/<id>"
}
```

### Step 7: Deploy to Azure

```bash
RESOURCE_GROUP="az204-durable-lab"
LOCATION="eastus"
STORAGE_ACCOUNT="az204durablestorage$RANDOM"
FUNCTION_APP="az204-durable-app-$RANDOM"

az group create --name $RESOURCE_GROUP --location $LOCATION

az storage account create \
  --name $STORAGE_ACCOUNT \
  --resource-group $RESOURCE_GROUP \
  --location $LOCATION \
  --sku Standard_LRS

az functionapp create \
  --name $FUNCTION_APP \
  --resource-group $RESOURCE_GROUP \
  --storage-account $STORAGE_ACCOUNT \
  --consumption-plan-location $LOCATION \
  --runtime dotnet-isolated \
  --runtime-version 8 \
  --functions-version 4

func azure functionapp publish $FUNCTION_APP

# Test the deployed function
FUNC_BASE_URL="https://$FUNCTION_APP.azurewebsites.net"

curl -X POST "$FUNC_BASE_URL/api/orders" \
  -H "Content-Type: application/json" \
  -d '{
    "orderId": "ORD-002",
    "email": "test@example.com",
    "total": 149.99,
    "items": [
      {"productId": "PROD-2", "quantity": 1, "unitPrice": 149.99}
    ]
  }'
```

### Step 8: Monitor in Azure Portal

1. Navigate to the Function App in the Azure Portal
2. Go to **Functions** > select the orchestrator function
3. Click **Monitor** to see orchestration history
4. Check Application Insights for detailed traces

### Cleanup

```bash
az group delete --name $RESOURCE_GROUP --yes --no-wait
```

---

## Summary of Skills Practiced

| Lab | Skills |
|-----|--------|
| Lab 1 | HTTP trigger, Cosmos DB input binding, Queue output binding, multi-output pattern, deployment |
| Lab 2 | Timer trigger with CRON, Queue trigger, Queue output binding, local development with Azurite |
| Lab 3 | Durable Functions, orchestrator, activity functions, client function, status polling, function chaining pattern |
