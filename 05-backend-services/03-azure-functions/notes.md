# Azure Functions - Comprehensive Study Notes

## 1. Azure Functions Overview

### What is Azure Functions?

Azure Functions is a **serverless compute service** that lets you run event-driven code without having to explicitly provision or manage infrastructure. You write the function code, and Azure handles the infrastructure, scaling, and runtime.

**Key characteristics:**
- **Event-driven execution** -- functions run in response to triggers (HTTP requests, messages, timers, etc.)
- **Automatic scaling** -- scales out based on demand (plan-dependent)
- **Pay-per-use** -- billed based on execution count and resource consumption (Consumption plan)
- **Polyglot** -- supports C#, JavaScript, TypeScript, Python, Java, PowerShell, Go, Rust (via custom handlers)

### Comparison: Azure Functions vs Logic Apps vs WebJobs

| Feature | Azure Functions | Logic Apps | WebJobs |
|---------|----------------|------------|---------|
| **Development** | Code-first | Designer-first (low-code) | Code-first |
| **Connectivity** | Built-in bindings + custom | 200+ managed connectors | N/A (custom code) |
| **Orchestration** | Durable Functions | Visual designer workflow | Manual implementation |
| **Monitoring** | Application Insights | Run history, Log Analytics | App Service logs |
| **Pricing** | Per execution or dedicated | Per execution or ISE | Part of App Service plan |
| **State** | Stateless (or Durable) | Stateful by default | Stateful |
| **Hosting** | Multiple plan options | Consumption, Standard, ISE | App Service plan (required) |
| **Triggers** | Multiple built-in triggers | Connectors + triggers | Timer, Queue, Blob, manual |

**When to choose Azure Functions:**
- Custom code with flexible trigger options
- Lightweight microservices and APIs
- Event processing and data transformation
- Need for Durable Functions orchestration

**When to choose Logic Apps:**
- Integration workflows with many SaaS connectors
- Business process automation with visual designer
- Low-code / no-code requirement

**When to choose WebJobs:**
- Need full control over the `JobHost` and retry logic
- Already running an App Service and want background tasks in the same plan
- Continuous processing (WebJobs SDK)

---

## 2. Hosting Plans

### Consumption Plan

- **Default hosting plan**
- Instances are added and removed dynamically based on incoming events
- **Timeout:** Default 5 minutes, maximum 10 minutes
- **Scaling:** Scales to zero when idle; automatic scale-out up to 200 instances
- **Cold start:** Yes -- instances are deallocated after idle period
- **Pricing:** Pay per execution (number of executions, execution time, memory used)
- **Memory:** 1.5 GB per instance
- **Storage:** Azure Files required (included)

### Premium Plan (Elastic Premium)

- **Pre-warmed instances** eliminate cold start
- **Timeout:** Default 30 minutes, configurable up to unlimited
- **Scaling:** Event-driven auto-scale with pre-warmed workers; up to 100 instances
- **Cold start:** No -- always has pre-warmed instances ready
- **VNet connectivity:** Full VNet integration support
- **Pricing:** Based on core-seconds and memory used across pre-warmed and active instances
- **Larger instances:** More CPU and memory options than Consumption

### Dedicated (App Service) Plan

- Functions run on the same VMs as other App Service apps
- **Timeout:** Default 30 minutes, unlimited if `Always On` is enabled
- **Scaling:** Manual or auto-scale based on App Service plan rules; not event-driven
- **Cold start:** No -- if `Always On` is enabled
- **Best for:** Long-running functions, predictable workloads, already paying for App Service plan
- **Pricing:** Standard App Service pricing (always running)

### Flex Consumption Plan

- **Newest plan option** (currently in preview/GA depending on region)
- Builds on Consumption with additional features
- **Per-function scaling** -- individual functions can scale independently
- **VNet support** -- networking features previously only in Premium
- **Configurable instance memory:** Choose instance sizes (e.g., 2048 MB, 4096 MB)
- **Fast scaling:** Improved cold start times compared to traditional Consumption
- **Always-ready instances:** Optional pre-provisioned instances (like Premium but more granular)
- **Concurrency control:** Configure maximum concurrent executions per instance

### Hosting Plan Comparison Summary

| Feature | Consumption | Premium | Dedicated | Flex Consumption |
|---------|------------|---------|-----------|-----------------|
| **Default timeout** | 5 min | 30 min | 30 min | 30 min |
| **Max timeout** | 10 min | Unlimited | Unlimited | Unlimited |
| **Max instances** | 200 | 100 | 10-30 (plan) | 1000 |
| **Cold start** | Yes | No | No (Always On) | Reduced |
| **VNet** | No | Yes | Yes | Yes |
| **Scale to zero** | Yes | No (min 1) | No | Yes |
| **Billing** | Per execution | Pre-warmed + usage | Always-on | Per execution + config |

> **Exam Tip:** Know which plan eliminates cold start (Premium), which scales to zero (Consumption, Flex Consumption), and which has unlimited timeout (Premium, Dedicated with Always On).

---

## 3. Function App Fundamentals

### Project Structure

A function app is the deployment and management unit. It contains one or more individual functions that share the same configuration, language runtime, and hosting plan.

```
FunctionApp/
  host.json              -- Global configuration for all functions
  local.settings.json    -- Local development settings (not deployed)
  Function1/
    function.json        -- Trigger and binding definitions (non-C#)
    index.js / run.csx   -- Function code
  Function2/
    function.json
    run.csx
```

### host.json

Global configuration file that affects all functions in the function app.

```json
{
  "version": "2.0",
  "logging": {
    "applicationInsights": {
      "samplingSettings": {
        "isEnabled": true,
        "excludedTypes": "Request"
      }
    },
    "logLevel": {
      "default": "Information",
      "Host.Results": "Error",
      "Function": "Error"
    }
  },
  "functionTimeout": "00:10:00",
  "extensions": {
    "http": {
      "routePrefix": "api",
      "maxOutstandingRequests": 200,
      "maxConcurrentRequests": 100
    },
    "queues": {
      "maxPollingInterval": "00:00:02",
      "visibilityTimeout": "00:00:30",
      "batchSize": 16,
      "maxDequeueCount": 5,
      "newBatchThreshold": 8
    },
    "cosmosDB": {
      "connectionMode": "Gateway",
      "protocol": "Https"
    }
  }
}
```

Key host.json settings:
- `functionTimeout` -- maximum execution time per function invocation
- `extensions.http.routePrefix` -- default is `api`; set to `""` to remove the prefix
- `extensions.queues.batchSize` -- number of queue messages to retrieve simultaneously
- `extensions.queues.maxDequeueCount` -- number of retry attempts before sending to poison queue

### function.json (Script-based Functions)

Defines triggers, input bindings, and output bindings for a specific function. In C# class libraries, this is replaced by attributes on the function method.

```json
{
  "bindings": [
    {
      "authLevel": "function",
      "type": "httpTrigger",
      "direction": "in",
      "name": "req",
      "methods": ["get", "post"],
      "route": "products/{id}"
    },
    {
      "type": "http",
      "direction": "out",
      "name": "$return"
    },
    {
      "type": "cosmosDB",
      "direction": "in",
      "name": "product",
      "databaseName": "ProductsDB",
      "containerName": "Items",
      "id": "{id}",
      "partitionKey": "{id}",
      "connectionStringSetting": "CosmosDBConnection"
    }
  ]
}
```

### local.settings.json

Used for **local development only**. Never deployed to Azure. Contains app settings, connection strings, and local runtime settings.

```json
{
  "IsEncrypted": false,
  "Values": {
    "AzureWebJobsStorage": "UseDevelopmentStorage=true",
    "FUNCTIONS_WORKER_RUNTIME": "dotnet-isolated",
    "CosmosDBConnection": "AccountEndpoint=https://...",
    "ServiceBusConnection": "Endpoint=sb://..."
  },
  "Host": {
    "LocalHttpPort": 7071,
    "CORS": "*"
  }
}
```

Key settings:
- `AzureWebJobsStorage` -- required storage account connection string (or `UseDevelopmentStorage=true` for Azurite)
- `FUNCTIONS_WORKER_RUNTIME` -- specifies the language runtime (`dotnet`, `dotnet-isolated`, `node`, `python`, `java`, `powershell`)

---

## 4. Triggers

A trigger defines **how** a function is invoked. Every function must have exactly one trigger. The trigger provides data to the function as a parameter.

### HTTP Trigger

- Invoked by an HTTP request (GET, POST, PUT, DELETE, etc.)
- Supports route parameters and query string binding
- Configurable authorization level
- Returns an HTTP response

```
Attribute: [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = "items/{id}")]
```

### Timer Trigger

- Runs on a schedule defined by a CRON expression
- Uses NCrontab format (6 fields): `{second} {minute} {hour} {day} {month} {day-of-week}`
- Requires `AzureWebJobsStorage` for coordination across instances

**Common CRON expressions:**

| Expression | Schedule |
|-----------|----------|
| `0 */5 * * * *` | Every 5 minutes |
| `0 0 * * * *` | Every hour (top of the hour) |
| `0 0 9 * * *` | Every day at 9:00 AM UTC |
| `0 30 9 * * 1-5` | Weekdays at 9:30 AM UTC |
| `0 0 0 1 * *` | First day of every month at midnight |
| `0 0 */2 * * *` | Every 2 hours |

```
Attribute: [TimerTrigger("0 */5 * * * *")]
```

> **Exam Tip:** Azure Functions uses 6-field CRON (includes seconds). Standard UNIX cron uses 5 fields. The `TimerInfo` parameter provides `ScheduleStatus` and `IsPastDue` properties.

### Blob Trigger

- Fires when a new or updated blob is detected in a specified container
- Can be slow (up to several minutes latency) on Consumption plan -- consider Event Grid trigger for faster response
- Blob path supports binding expressions: `samples-workitems/{name}`

```
Attribute: [BlobTrigger("container/{name}", Connection = "StorageConnection")]
```

### Queue Trigger

- Fires when a new message arrives in an Azure Storage Queue
- Automatically removes the message after successful processing
- Failed messages are sent to a poison queue (`{queue-name}-poison`) after `maxDequeueCount` retries
- Supports batch processing via `batchSize` in host.json

```
Attribute: [QueueTrigger("myqueue", Connection = "StorageConnection")]
```

### Cosmos DB Trigger

- Uses the Cosmos DB change feed to detect inserts and updates
- Does **not** detect deletes (unless using soft-delete pattern)
- Requires a **lease container** to track change feed progress
- Processes changes in the order they occur within a partition

```
Attribute: [CosmosDBTrigger("database", "container", Connection = "CosmosConnection", LeaseContainerName = "leases")]
```

### Event Grid Trigger

- Responds to Azure Event Grid events
- Low-latency event delivery
- Can handle events from any Event Grid publisher (Azure services, custom topics)

### Event Hub Trigger

- Processes events from Azure Event Hubs
- Designed for high-throughput streaming scenarios
- Supports batching and checkpointing

### Service Bus Trigger

- Triggered by messages on a Service Bus queue or topic subscription
- Supports sessions and dead-letter queue processing
- Auto-complete or manual completion of messages

---

## 5. Input Bindings

Input bindings allow a function to **read data** from an external service without writing boilerplate connection code. They are evaluated when the function is triggered.

### Blob Input Binding

Read a specific blob based on binding expressions:

```
[BlobInput("container/{queueTrigger}", Connection = "StorageConnection")] string blobContent
```

### Cosmos DB Input Binding

Read a document by ID, or run a SQL query:

```
[CosmosDBInput("database", "container", Connection = "CosmosConnection",
    Id = "{id}", PartitionKey = "{partitionKey}")] MyDocument document
```

Or with a SQL query:

```
[CosmosDBInput("database", "container", Connection = "CosmosConnection",
    SqlQuery = "SELECT * FROM c WHERE c.status = {status}")] IEnumerable<MyDocument> documents
```

### Table Storage Input Binding

Read entities from Azure Table Storage:

```
[TableInput("MyTable", "{partitionKey}", "{rowKey}", Connection = "StorageConnection")] MyEntity entity
```

### Binding Expressions

Binding expressions use curly braces `{expression}` to reference:
- **Trigger data:** `{queueTrigger}`, `{name}` from blob path
- **App settings:** `%MySetting%`
- **GUID:** `{rand-guid}`
- **DateTime:** `{DateTime}` (UTC time when function starts)

---

## 6. Output Bindings

Output bindings allow a function to **write data** to an external service. A function can have multiple output bindings.

### Common Output Bindings

| Binding | Attribute | Description |
|---------|-----------|-------------|
| Blob Storage | `[BlobOutput]` | Write or create blobs |
| Queue Storage | `[QueueOutput]` | Send messages to a queue |
| Cosmos DB | `[CosmosDBOutput]` | Write/upsert documents |
| Event Hub | `[EventHubOutput]` | Send events to Event Hub |
| Service Bus | `[ServiceBusOutput]` | Send messages to Service Bus queue/topic |
| HTTP | `return` or `[HttpResult]` | Return HTTP response (HTTP trigger only) |
| SendGrid | `[SendGridOutput]` | Send emails via SendGrid |
| Twilio | `[TwilioSmsOutput]` | Send SMS via Twilio |
| SignalR | `[SignalROutput]` | Send messages to SignalR clients |

### Multiple Output Bindings (Isolated Worker)

In the isolated worker model, use a class with multiple output binding properties:

```csharp
public class MultiOutput
{
    [QueueOutput("output-queue")]
    public string QueueMessage { get; set; }

    [BlobOutput("output-container/{rand-guid}.txt")]
    public string BlobContent { get; set; }

    public HttpResponseData HttpResponse { get; set; }
}
```

---

## 7. Durable Functions

Durable Functions is an extension of Azure Functions that lets you write **stateful** functions in a serverless environment. It manages state, checkpoints, and restarts automatically.

### Function Types

| Type | Description | Decorator/Attribute |
|------|-------------|-------------------|
| **Orchestrator** | Defines the workflow; calls activity functions; must be deterministic | `[OrchestrationTrigger]` |
| **Activity** | Unit of work; called by orchestrator; can be retried | `[ActivityTrigger]` |
| **Entity** | Manages durable state; actor-like pattern | `[EntityTrigger]` |
| **Client** | Starts orchestrations; sends signals to entities | `[DurableClient]` |

### Orchestrator Determinism Rules

Orchestrator functions must be **deterministic** because they are replayed:
- Do NOT use `DateTime.Now` or `DateTime.UtcNow` -- use `context.CurrentUtcDateTime`
- Do NOT use `Guid.NewGuid()` -- use `context.NewGuid()`
- Do NOT use random numbers or non-deterministic APIs
- Do NOT perform I/O directly -- delegate to activity functions
- Do NOT start async work with `Task.Run` -- use `context.CallActivityAsync`
- Do NOT use static variables or environment variables that may change
- Do NOT write infinite loops -- use `context.ContinueAsNew()`

### Application Patterns

#### Pattern 1: Function Chaining

Execute a sequence of functions in a specific order, where the output of one function is the input to the next.

```
F1 -> F2 -> F3 -> F4
```

**Use case:** Multi-step data processing pipeline, order fulfillment workflow.

#### Pattern 2: Fan-Out / Fan-In

Execute multiple functions in parallel, then wait for all to complete and aggregate results.

```
       -> F1 --\
Start -> F2 --> Aggregate -> Result
       -> F3 --/
```

**Use case:** Parallel file processing, sending notifications to multiple recipients, batch operations.

#### Pattern 3: Async HTTP APIs

Expose a long-running orchestration via HTTP. The client receives a status URL to poll for completion.

The Durable Functions HTTP API provides built-in endpoints:
- `POST /api/orchestrators/{functionName}` -- Start orchestration
- `GET /api/instances/{instanceId}` -- Get status
- `POST /api/instances/{instanceId}/terminate` -- Terminate
- `POST /api/instances/{instanceId}/raiseEvent/{eventName}` -- Send event

**Use case:** Long-running batch jobs, report generation, any workflow that exceeds HTTP timeout.

#### Pattern 4: Monitor

Implements a recurring process that polls for a condition, with flexible intervals and timeouts.

```
Start -> Check Condition -> Wait -> Check Condition -> ... -> Done
```

**Use case:** Polling an external API for completion, waiting for a resource to be provisioned.

#### Pattern 5: Human Interaction

An orchestration that pauses and waits for an external event (human approval, manual step).

```
Start -> Send Notification -> Wait for Approval (with timeout) -> Process Result
```

**Use case:** Approval workflows, document review, escalation processes.

> **Exam Tip:** Be able to match a scenario description to the correct Durable Functions pattern. Fan-out/fan-in is the most commonly tested.

---

## 8. Development Models

### In-Process Model (Legacy -- .NET only)

- Function runs in the **same process** as the Functions host
- Uses `Microsoft.NET.Sdk.Functions` SDK
- Direct access to host APIs
- Limited to .NET versions supported by the Functions runtime
- **Being deprecated** -- Microsoft recommends migrating to isolated worker model

### Isolated Worker Model (Recommended)

- Function runs in a **separate worker process**
- Uses `Microsoft.Azure.Functions.Worker` SDK
- Supports latest .NET versions (.NET 8, .NET 9) independently of the host
- Better control over dependency injection, middleware, startup
- Supports all function features (Durable Functions, bindings, etc.)
- Cross-platform and cross-language consistency

### Key Differences

| Feature | In-Process | Isolated Worker |
|---------|-----------|----------------|
| .NET version coupling | Tied to Functions runtime | Independent |
| Entry point | Function methods only | `Program.cs` with `HostBuilder` |
| Dependency injection | `Startup` class with `FunctionsStartup` | Standard `HostBuilder` DI |
| Middleware | Not supported | Custom middleware pipeline |
| Binding types | Native .NET types | Serialized types / POCO |
| NuGet packages | `Microsoft.NET.Sdk.Functions` | `Microsoft.Azure.Functions.Worker` |

### Dependency Injection (Isolated Worker)

```csharp
var host = new HostBuilder()
    .ConfigureFunctionsWebApplication()
    .ConfigureServices(services =>
    {
        services.AddSingleton<IMyService, MyService>();
        services.AddHttpClient();
        services.AddApplicationInsightsTelemetryWorkerService();
        services.ConfigureFunctionsApplicationInsights();
    })
    .Build();

host.Run();
```

---

## 9. Security

### Authorization Levels (HTTP Triggers)

| Level | Description | Key Required |
|-------|-------------|-------------|
| **Anonymous** | No authentication required | No |
| **Function** | Function-specific API key required | Yes (function key or master key) |
| **Admin** | Master key required | Yes (master key only) |

**How keys are passed:**
- Query string parameter: `?code=<API_KEY>`
- HTTP header: `x-functions-key: <API_KEY>`

**Key types:**
- **Function keys** -- scoped to a specific function
- **Host keys** -- scoped to all functions in the function app
- **Master key** (`_master`) -- admin access; cannot be revoked, only renewed
- **System keys** -- used by extensions (e.g., Event Grid validation)

> **Exam Tip:** Function-level authorization uses either a function-specific key or the master key. Admin-level authorization requires the master key only. Anonymous requires no key.

### Additional Security

- **Managed Identity** -- access Azure resources without storing credentials
- **Azure AD Authentication** -- integrate with App Service Authentication (Easy Auth)
- **VNet Integration** -- restrict access via Private Endpoints (Premium / Dedicated)
- **CORS configuration** -- control cross-origin requests

---

## 10. Best Practices

### Stateless Design
- Do not store state in static variables or instance fields
- Use external storage (Table Storage, Cosmos DB, Redis) for shared state
- Exception: Durable Functions manage state automatically

### Defensive Coding
- Validate all input data
- Handle exceptions gracefully; use try-catch blocks
- Implement retry policies for transient failures
- Use `ILogger` for structured logging

### Idempotent Design
- Functions should produce the same result if called multiple times with the same input
- Queue triggers and Event Hub triggers may deliver messages more than once (at-least-once delivery)
- Use unique identifiers to detect and ignore duplicate processing
- Design database operations to be idempotent (upsert instead of insert)

### Performance
- Minimize cold start by using Premium plan or Flex Consumption always-ready instances
- Reuse HTTP clients via dependency injection (avoid `new HttpClient()` in function body)
- Use async/await for I/O operations
- Keep functions focused and short-lived

### Connection Management
- Use static/singleton clients for external services
- Configure connection pooling appropriately
- Avoid opening new connections on every function invocation

### Monitoring
- Enable Application Insights for production workloads
- Use structured logging with `ILogger<T>`
- Monitor function execution duration, failure rates, and throughput
- Set up alerts for poison queue messages and function failures

---

## Identity-Based Connections (AI-200 Addition)

### Overview

Azure Functions supports identity-based connections as an alternative to connection strings for triggers and bindings. This eliminates the need to store secrets in application settings and aligns with zero-trust security principles.

### How Identity-Based Connections Work

Instead of a connection string like:
```
ServiceBusConnection = "Endpoint=sb://mynamespace.servicebus.windows.net/;SharedAccessKeyName=...;SharedAccessKey=..."
```

You configure a set of properties:
```
ServiceBusConnection__fullyQualifiedNamespace = "mynamespace.servicebus.windows.net"
```

The `__fullyQualifiedNamespace` suffix tells the Functions runtime to use the function app's managed identity to authenticate instead of a connection string.

### Supported Services for Identity-Based Connections

| Service | Connection Property | Required Role |
|---------|-------------------|---------------|
| Azure Service Bus | `__fullyQualifiedNamespace` | Azure Service Bus Data Receiver / Data Sender |
| Azure Event Hubs | `__fullyQualifiedNamespace` | Azure Event Hubs Data Receiver / Data Sender |
| Azure Storage (Blobs) | `__serviceUri` | Storage Blob Data Contributor |
| Azure Storage (Queues) | `__queueServiceUri` | Storage Queue Data Contributor |
| Azure Cosmos DB | `__accountEndpoint` | Cosmos DB Built-in Data Contributor |
| Azure SQL | Connection string with `Authentication=Active Directory Managed Identity` | db_datareader / db_datawriter |

### Configuring Identity-Based Connections

#### Step 1: Enable Managed Identity

```bash
# Enable system-assigned managed identity
az functionapp identity assign --name myfunc --resource-group myRG

# Or use a user-assigned managed identity
az functionapp identity assign --name myfunc --resource-group myRG \
  --identities /subscriptions/.../resourceGroups/.../providers/Microsoft.ManagedIdentity/userAssignedIdentities/myIdentity
```

#### Step 2: Assign RBAC Roles

```bash
# Get the principal ID
PRINCIPAL_ID=$(az functionapp identity show --name myfunc --resource-group myRG --query principalId -o tsv)

# Assign Service Bus Data Receiver role
az role assignment create --assignee $PRINCIPAL_ID \
  --role "Azure Service Bus Data Receiver" \
  --scope "/subscriptions/.../resourceGroups/.../providers/Microsoft.ServiceBus/namespaces/myNS"

# Assign Storage Blob Data Contributor role
az role assignment create --assignee $PRINCIPAL_ID \
  --role "Storage Blob Data Contributor" \
  --scope "/subscriptions/.../resourceGroups/.../providers/Microsoft.Storage/storageAccounts/myStorage"
```

#### Step 3: Configure App Settings (Identity-Based)

```bash
# Service Bus trigger --- identity-based
az functionapp config appsettings set --name myfunc --resource-group myRG \
  --settings "ServiceBusConnection__fullyQualifiedNamespace=mynamespace.servicebus.windows.net"

# Blob trigger --- identity-based
az functionapp config appsettings set --name myfunc --resource-group myRG \
  --settings "StorageConnection__serviceUri=https://mystorage.blob.core.windows.net"

# Cosmos DB trigger --- identity-based
az functionapp config appsettings set --name myfunc --resource-group myRG \
  --settings "CosmosConnection__accountEndpoint=https://mycosmos.documents.azure.com:443/"
```

### Identity-Based Trigger Examples

#### Service Bus Trigger with Managed Identity

```csharp
// No connection string needed --- uses __fullyQualifiedNamespace setting
[Function("ProcessOrder")]
public async Task Run(
    [ServiceBusTrigger("orders", Connection = "ServiceBusConnection")] ServiceBusReceivedMessage message,
    FunctionContext context)
{
    var logger = context.GetLogger("ProcessOrder");
    logger.LogInformation($"Processing order: {message.Body}");
    // The runtime authenticates using the function app's managed identity
}
```

App settings:
```
ServiceBusConnection__fullyQualifiedNamespace = mynamespace.servicebus.windows.net
```

#### Blob Trigger with Managed Identity

```csharp
[Function("ProcessBlob")]
public async Task Run(
    [BlobTrigger("uploads/{name}", Connection = "StorageConnection")] BlobClient blobClient,
    string name,
    FunctionContext context)
{
    var logger = context.GetLogger("ProcessBlob");
    var content = await blobClient.DownloadContentAsync();
    logger.LogInformation($"Processing blob: {name}, size: {content.Value.Content.ToMemory().Length}");
}
```

App settings:
```
StorageConnection__serviceUri = https://mystorage.blob.core.windows.net
```

### Key Vault References in Function App Settings

Instead of storing secrets directly in app settings, reference Azure Key Vault secrets:

```
@Microsoft.KeyVault(SecretUri=https://myvault.vault.azure.net/secrets/MySecret/)
@Microsoft.KeyVault(VaultName=myvault;SecretName=MySecret)
@Microsoft.KeyVault(VaultName=myvault;SecretName=MySecret;SecretVersion=abc123)
```

#### Configuration

```bash
# Grant Key Vault access to the function app's managed identity
az keyvault set-policy --name myvault --resource-group myRG \
  --object-id $PRINCIPAL_ID --secret-permissions get

# Or use RBAC (recommended):
az role assignment create --assignee $PRINCIPAL_ID \
  --role "Key Vault Secrets User" \
  --scope "/subscriptions/.../resourceGroups/.../providers/Microsoft.KeyVault/vaults/myvault"

# Set app setting with Key Vault reference
az functionapp config appsettings set --name myfunc --resource-group myRG \
  --settings "MyApiKey=@Microsoft.KeyVault(VaultName=myvault;SecretName=ApiKey)"
```

**Key points:**
- The function app needs a managed identity with access to the Key Vault
- Key Vault references are resolved at app startup and cached
- When the secret rotates in Key Vault, the app setting updates automatically (with some delay)
- Works with both system-assigned and user-assigned managed identities
- Supported on all hosting plans (Consumption, Premium, Dedicated, Flex Consumption)

### AzureWebJobsStorage with Managed Identity

The `AzureWebJobsStorage` setting (required for triggers/bindings) can also use identity-based connections:

```bash
# Replace connection string with identity-based settings
az functionapp config appsettings set --name myfunc --resource-group myRG \
  --settings "AzureWebJobsStorage__accountName=mystorageaccount"
```

This eliminates the storage account connection string from app settings entirely. The function app's managed identity needs **Storage Blob Data Owner** and **Storage Queue Data Contributor** roles on the storage account.

### Exam Tips for Identity-Based Connections

1. **The `__` (double underscore) suffix** is the key indicator of identity-based connections.
2. **System-assigned identity is simplest** but tied to the resource lifecycle.
3. **User-assigned identity** is portable across resources and survives resource deletion/recreation.
4. **Key Vault references** use the `@Microsoft.KeyVault(...)` syntax in app settings.
5. **Identity-based connections require RBAC role assignments** on the target resource.
6. **AzureWebJobsStorage** can use `__accountName` suffix for identity-based storage access.
