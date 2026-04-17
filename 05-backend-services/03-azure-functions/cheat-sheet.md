# Azure Functions - Cheat Sheet

## Hosting Plan Comparison

| Feature | Consumption | Premium | Dedicated (App Service) | Flex Consumption |
|---------|------------|---------|------------------------|-----------------|
| **Default timeout** | 5 min | 30 min | 30 min | 30 min |
| **Max timeout** | 10 min | Unlimited | Unlimited (Always On) | Unlimited |
| **Max scale-out** | 200 instances | 100 instances | 10-30 (plan-dependent) | 1000 instances |
| **Cold start** | Yes | No (pre-warmed) | No (with Always On) | Reduced |
| **Scale to zero** | Yes | No (min 1 instance) | No | Yes |
| **VNet integration** | No | Yes | Yes | Yes |
| **Scaling type** | Event-driven | Event-driven | Manual/autoscale rules | Event-driven |
| **Pricing** | Pay per execution | Pre-warmed + usage | Always-on (plan cost) | Per execution + config |
| **Min instances** | 0 | 1 | 1 | 0 |
| **Always-ready** | No | Yes | Yes (Always On) | Optional |
| **Best for** | Sporadic workloads | Production APIs | Predictable / long-running | VNet + scale to zero |

---

## Common Triggers and Binding Attributes (Isolated Worker Model)

### Triggers

| Trigger | Attribute | Key Properties |
|---------|-----------|---------------|
| HTTP | `[HttpTrigger]` | `AuthorizationLevel`, `methods`, `Route` |
| Timer | `[TimerTrigger]` | CRON expression string |
| Blob | `[BlobTrigger]` | `path`, `Connection` |
| Queue | `[QueueTrigger]` | `queueName`, `Connection` |
| Cosmos DB | `[CosmosDBTrigger]` | `databaseName`, `containerName`, `Connection`, `LeaseContainerName` |
| Event Grid | `[EventGridTrigger]` | -- |
| Event Hub | `[EventHubTrigger]` | `eventHubName`, `Connection`, `ConsumerGroup` |
| Service Bus | `[ServiceBusTrigger]` | `queueName` or `topicName`+`subscriptionName`, `Connection` |

### Input Bindings

| Binding | Attribute | Key Properties |
|---------|-----------|---------------|
| Blob | `[BlobInput]` | `path`, `Connection` |
| Cosmos DB | `[CosmosDBInput]` | `databaseName`, `containerName`, `Connection`, `Id`, `PartitionKey`, `SqlQuery` |
| Table | `[TableInput]` | `tableName`, `partitionKey`, `rowKey`, `Connection` |

### Output Bindings

| Binding | Attribute | Key Properties |
|---------|-----------|---------------|
| Blob | `[BlobOutput]` | `path`, `Connection` |
| Queue | `[QueueOutput]` | `queueName`, `Connection` |
| Cosmos DB | `[CosmosDBOutput]` | `databaseName`, `containerName`, `Connection` |
| Event Hub | `[EventHubOutput]` | `eventHubName`, `Connection` |
| Service Bus | `[ServiceBusOutput]` | `queueOrTopicName`, `Connection` |
| Table | `[TableOutput]` | `tableName`, `Connection` |

---

## CRON Expression Reference (6-field NCrontab)

**Format:** `{second} {minute} {hour} {day} {month} {day-of-week}`

| Expression | Schedule |
|-----------|----------|
| `0 */5 * * * *` | Every 5 minutes |
| `0 0 * * * *` | Top of every hour |
| `0 0 */2 * * *` | Every 2 hours |
| `0 30 9 * * *` | Daily at 9:30 AM UTC |
| `0 0 9 * * 1-5` | Weekdays at 9:00 AM UTC |
| `0 0 0 * * *` | Daily at midnight UTC |
| `0 0 0 1 * *` | First of every month at midnight |
| `0 0 0 * * 0` | Every Sunday at midnight |
| `0 0 9,17 * * *` | 9:00 AM and 5:00 PM daily |
| `0 */30 8-17 * * 1-5` | Every 30 min, 8 AM-5 PM, weekdays |

**Special characters:**
- `*` = any value
- `*/n` = every n intervals
- `n-m` = range
- `n,m` = list
- Day of week: 0=Sunday, 1=Monday ... 6=Saturday (or SUN, MON ... SAT)

> Remember: Azure Functions uses 6 fields (includes seconds). Standard UNIX cron uses 5 fields.

---

## Durable Functions Pattern Decision Tree

```
What is the workflow shape?

Is it a sequence of steps where each depends on the previous?
  --> FUNCTION CHAINING

Do you need to run multiple tasks in parallel and aggregate results?
  --> FAN-OUT / FAN-IN

Is it a long-running operation that a client needs to poll for completion?
  --> ASYNC HTTP APIs

Do you need to periodically check a condition until it is met?
  --> MONITOR PATTERN

Does the workflow need to pause and wait for external input (human approval)?
  --> HUMAN INTERACTION
```

### Quick Pattern Reference

| Pattern | Key Methods | Use Case |
|---------|------------|----------|
| **Function Chaining** | Sequential `CallActivityAsync` | Order processing pipeline |
| **Fan-Out/Fan-In** | Multiple `CallActivityAsync` + `Task.WhenAll` | Parallel batch processing |
| **Async HTTP APIs** | `CreateCheckStatusResponseAsync` | Long-running jobs with polling |
| **Monitor** | `CreateTimer` + `ContinueAsNew` | Poll until condition met |
| **Human Interaction** | `WaitForExternalEvent` + `CreateTimer` | Approval workflows with timeout |

### Orchestrator Rules (Must Be Deterministic)

| Do NOT Use | Use Instead |
|-----------|-------------|
| `DateTime.Now` / `DateTime.UtcNow` | `context.CurrentUtcDateTime` |
| `Guid.NewGuid()` | `context.NewGuid()` |
| `Thread.Sleep` / `Task.Delay` | `context.CreateTimer()` |
| Direct I/O (HTTP, DB, file) | `context.CallActivityAsync()` |
| `Task.Run` / `Task.Factory.StartNew` | `context.CallActivityAsync()` |
| Static mutable variables | Pass state through activity results |
| Environment variables (mutable) | Activity functions for config reads |
| Infinite loops | `context.ContinueAsNew()` |

### Durable Function Types

| Type | Trigger Attribute | Role |
|------|------------------|------|
| Orchestrator | `[OrchestrationTrigger]` | Defines workflow, calls activities |
| Activity | `[ActivityTrigger]` | Does the actual work (I/O, computation) |
| Entity | `[EntityTrigger]` | Manages durable state (actor model) |
| Client | `[DurableClient]` | Starts/queries/terminates orchestrations |

---

## Authorization Levels

| Level | Attribute Value | Key Required | Accepted Keys |
|-------|----------------|-------------|---------------|
| Anonymous | `AuthorizationLevel.Anonymous` | No | None |
| Function | `AuthorizationLevel.Function` | Yes | Function key, host key, or master key |
| Admin | `AuthorizationLevel.Admin` | Yes | Master key only |

**Key delivery methods:**
- Query string: `?code=<key>`
- HTTP header: `x-functions-key: <key>`

---

## Key Configuration Files

| File | Scope | Deployed? | Purpose |
|------|-------|-----------|---------|
| `host.json` | All functions in app | Yes | Global config (timeout, extensions, logging) |
| `function.json` | Single function | Yes | Trigger/binding definitions (script-based only) |
| `local.settings.json` | Development only | No | App settings, connection strings for local dev |

---

## Essential App Settings

| Setting | Purpose |
|---------|---------|
| `AzureWebJobsStorage` | Required storage account for runtime operations |
| `FUNCTIONS_WORKER_RUNTIME` | Language runtime (`dotnet-isolated`, `node`, `python`, `java`, `powershell`) |
| `FUNCTIONS_EXTENSION_VERSION` | Functions runtime version (`~4`) |
| `WEBSITE_RUN_FROM_PACKAGE` | Deploy from a package file (`1` or URL) |
| `APPINSIGHTS_INSTRUMENTATIONKEY` | Application Insights integration |

---

## Exam Gotchas

1. **Consumption plan max timeout is 10 minutes, not unlimited.** The default is 5 minutes. Premium and Dedicated support unlimited.

2. **Every function has exactly one trigger.** Multiple input and output bindings are allowed, but never multiple triggers.

3. **Cosmos DB trigger does not detect deletes.** The change feed captures inserts and updates only. Use a soft-delete pattern for delete detection.

4. **Azure Functions CRON uses 6 fields (includes seconds).** `0 */5 * * * *` (every 5 minutes) is correct. `*/5 * * * *` is 5-field UNIX cron and will not work.

5. **`{queueTrigger}` is the binding expression for queue message content.** Not `{message}` or `{body}`.

6. **Poison queue naming convention is `{queue-name}-poison`.** Default `maxDequeueCount` is 5.

7. **Orchestrator functions must be deterministic.** No `DateTime.Now`, no `Guid.NewGuid()`, no direct I/O. These are replayed during recovery.

8. **Isolated worker model is recommended for all new .NET projects.** In-process model is being deprecated. Know the difference between `Microsoft.NET.Sdk.Functions` (in-process) and `Microsoft.Azure.Functions.Worker` (isolated).

9. **Premium plan pre-warmed instances eliminate cold start** but the plan does not scale to zero (minimum 1 instance always running).

10. **`AzureWebJobsStorage` is required for all function apps.** It stores function keys, timer leases, Durable Functions state, and more. Even HTTP-only functions need it.

11. **Admin authorization level requires the master key only.** Function-level accepts either a function key or the master key. Do not confuse the two.

12. **Blob trigger can have latency on the Consumption plan.** For near-real-time blob processing, use an Event Grid trigger with a blob storage event.

13. **Fan-out/fan-in uses `Task.WhenAll()`** to wait for all parallel activities to complete. Do not use `await` on individual tasks before calling `WhenAll`.

14. **`local.settings.json` is never deployed to Azure.** Use `az functionapp config appsettings set` or the Azure Portal to configure app settings in production.

15. **Flex Consumption is the newest plan** that combines Consumption's scale-to-zero with Premium's VNet support and configurable instance sizes. Know it exists for exam questions about plan selection with VNet requirements and cost optimization.

---

## Managed Identity & Key Vault --- Quick Reference

### Enable Managed Identity

```bash
# System-assigned
az functionapp identity assign --name myfunc --resource-group myRG

# User-assigned
az functionapp identity assign --name myfunc --resource-group myRG \
  --identities <identity-resource-id>

# Show identity
az functionapp identity show --name myfunc --resource-group myRG
```

### Identity-Based Connection Settings

| Service | Setting Suffix | Example |
|---------|---------------|---------|
| Service Bus | `__fullyQualifiedNamespace` | `mynamespace.servicebus.windows.net` |
| Event Hubs | `__fullyQualifiedNamespace` | `mynamespace.servicebus.windows.net` |
| Storage (Blobs) | `__serviceUri` | `https://mystorage.blob.core.windows.net` |
| Storage (Queues) | `__queueServiceUri` | `https://mystorage.queue.core.windows.net` |
| Cosmos DB | `__accountEndpoint` | `https://mycosmos.documents.azure.com:443/` |
| AzureWebJobsStorage | `__accountName` | `mystorageaccount` |

### Required RBAC Roles

| Service | Operation | Role |
|---------|-----------|------|
| Service Bus | Trigger (receive) | Azure Service Bus Data Receiver |
| Service Bus | Output (send) | Azure Service Bus Data Sender |
| Event Hubs | Trigger (receive) | Azure Event Hubs Data Receiver |
| Event Hubs | Output (send) | Azure Event Hubs Data Sender |
| Blob Storage | Trigger/Input/Output | Storage Blob Data Contributor |
| Queue Storage | Trigger/Output | Storage Queue Data Contributor |
| Cosmos DB | Trigger/Input/Output | Cosmos DB Built-in Data Contributor |
| Key Vault | Read secrets | Key Vault Secrets User |
| Storage (WebJobs) | Runtime storage | Storage Blob Data Owner + Storage Queue Data Contributor |

### Key Vault Reference Syntax

```
# Full URI (with optional version)
@Microsoft.KeyVault(SecretUri=https://myvault.vault.azure.net/secrets/MySecret/)

# Short form
@Microsoft.KeyVault(VaultName=myvault;SecretName=MySecret)

# With specific version
@Microsoft.KeyVault(VaultName=myvault;SecretName=MySecret;SecretVersion=abc123)
```

### Identity Gotchas

1. **Double underscore (`__`)** in setting names indicates identity-based connection.
2. **Key Vault references** need the managed identity to have Key Vault access (policy or RBAC).
3. **AzureWebJobsStorage** requires **Storage Blob Data Owner** (not just Contributor) for identity-based access.
4. **Role assignment propagation** can take up to 5 minutes after creation.
5. **User-assigned identity** must be specified in the connection setting if multiple identities are assigned.
