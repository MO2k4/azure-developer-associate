# Azure Functions - Practice Questions

## Question 1: Hosting Plan Timeout

You are developing an Azure Function that processes large files. The processing takes approximately 15 minutes per file. You need to choose a hosting plan that supports this execution time with the lowest cost. What should you use?

**A.** Consumption plan with `functionTimeout` set to 15 minutes
**B.** Premium plan
**C.** Dedicated (App Service) plan with Always On enabled
**D.** Consumption plan (default settings)

<details>
<summary>Answer</summary>

**B. Premium plan**

The Consumption plan has a maximum timeout of 10 minutes, so it cannot support 15-minute executions regardless of configuration. The Premium plan supports unlimited timeout and is more cost-effective than a Dedicated plan for variable workloads because it can scale down (though not to zero). The Dedicated plan would also work but is typically more expensive for event-driven workloads. Option D is wrong because the default Consumption timeout is only 5 minutes.
</details>

---

## Question 2: Trigger Count

You are creating a new Azure Function. How many triggers can a function have?

**A.** Zero or one
**B.** Exactly one
**C.** One or more
**D.** Up to five

<details>
<summary>Answer</summary>

**B. Exactly one**

Every Azure Function must have exactly one trigger. The trigger defines how the function is invoked and provides the input data. A function cannot have zero triggers or multiple triggers. However, a function can have multiple input and output bindings.
</details>

---

## Question 3: Cold Start Elimination

Your company runs HTTP-triggered Azure Functions that serve customer-facing APIs. Users are complaining about intermittent slow response times. You determine the issue is cold start latency. Which hosting plan should you use to eliminate cold starts while maintaining automatic scaling?

**A.** Consumption plan
**B.** Premium plan
**C.** Dedicated plan without Always On
**D.** Flex Consumption plan

<details>
<summary>Answer</summary>

**B. Premium plan**

The Premium plan provides pre-warmed instances that eliminate cold starts while still supporting event-driven automatic scaling. The Consumption plan scales to zero and causes cold starts. A Dedicated plan without Always On also has cold starts. Flex Consumption reduces cold start times and supports always-ready instances, but the Premium plan is the established answer for fully eliminating cold starts with automatic scaling.
</details>

---

## Question 4: CRON Expression

You need a Timer-triggered function to run at 9:30 AM UTC every weekday (Monday through Friday). Which CRON expression is correct?

**A.** `30 9 * * 1-5`
**B.** `0 30 9 * * 1-5`
**C.** `0 30 9 * * MON-FRI`
**D.** Both B and C

<details>
<summary>Answer</summary>

**D. Both B and C**

Azure Functions uses the NCrontab library with a 6-field format: `{second} {minute} {hour} {day} {month} {day-of-week}`. Both `1-5` and `MON-FRI` are valid representations for weekdays. Option A is wrong because it uses the 5-field UNIX cron format (missing the seconds field), which Azure Functions does not support.
</details>

---

## Question 5: Durable Functions Pattern

You are building an image processing pipeline. When a batch of images is uploaded, you need to resize each image in parallel and then create a composite thumbnail from all the resized images. Which Durable Functions pattern should you use?

**A.** Function chaining
**B.** Fan-out/fan-in
**C.** Async HTTP APIs
**D.** Monitor pattern

<details>
<summary>Answer</summary>

**B. Fan-out/fan-in**

The fan-out/fan-in pattern is designed for executing multiple activities in parallel and then aggregating the results. In this scenario, each image resize runs as a parallel activity (fan-out), and the composite thumbnail creation aggregates all results (fan-in). Function chaining would process images sequentially, which is inefficient. Async HTTP APIs handle long-running requests with polling. The monitor pattern is for recurring condition checks.
</details>

---

## Question 6: Queue Trigger Poison Messages

An Azure Function with a Queue trigger is failing to process a specific message. After the function throws an exception multiple times, what happens to the message by default?

**A.** The message is deleted from the queue
**B.** The message is moved to a poison queue named `{queue-name}-poison`
**C.** The message remains in the original queue indefinitely
**D.** The function app is stopped

<details>
<summary>Answer</summary>

**B. The message is moved to a poison queue named `{queue-name}-poison`**

After the dequeue count exceeds `maxDequeueCount` (default is 5), the message is automatically moved to a poison queue named `{original-queue-name}-poison`. This prevents a single bad message from blocking the entire queue. The dequeue count is configurable in host.json under `extensions.queues.maxDequeueCount`.
</details>

---

## Question 7: Cosmos DB Trigger Behavior

You have an Azure Function with a Cosmos DB trigger that monitors a container for changes. Which statement is true about the Cosmos DB trigger?

**A.** It detects inserts, updates, and deletes
**B.** It detects inserts and updates only
**C.** It detects inserts only
**D.** It detects updates and deletes only

<details>
<summary>Answer</summary>

**B. It detects inserts and updates only**

The Cosmos DB trigger uses the change feed, which captures inserts and updates (replacements) to documents. The change feed does not capture deletes. To handle deletes, you must implement a soft-delete pattern where documents are marked as deleted (an update) rather than physically removed.
</details>

---

## Question 8: Binding Expressions

You have a Queue-triggered function that receives a message containing a blob filename. You need an input binding that reads the corresponding blob. Which binding expression correctly references the queue message content in the blob path?

**A.** `[BlobInput("container/{name}")]`
**B.** `[BlobInput("container/{queueTrigger}")]`
**C.** `[BlobInput("container/{message}")]`
**D.** `[BlobInput("container/$queueTrigger")]`

<details>
<summary>Answer</summary>

**B. `[BlobInput("container/{queueTrigger}")]`**

The `{queueTrigger}` binding expression resolves to the content of the queue message. This is a special built-in binding expression for queue triggers. Option A uses `{name}` which is for blob triggers. Option C uses an arbitrary name that is not bound to anything. Option D uses incorrect syntax -- binding expressions use curly braces `{}`, not `$`.
</details>

---

## Question 9: Authorization Levels

You are developing an HTTP-triggered Azure Function. The function should be accessible only by administrators using the master key. Which authorization level should you configure?

**A.** Anonymous
**B.** Function
**C.** Admin
**D.** System

<details>
<summary>Answer</summary>

**C. Admin**

The Admin authorization level requires the master key (`_master`). Function-level authorization accepts either a function-specific key or the master key. Anonymous requires no key at all. System is not an authorization level for HTTP triggers -- system keys are used by extensions like Event Grid.
</details>

---

## Question 10: Orchestrator Determinism

You are writing a Durable Functions orchestrator. Which of the following is allowed inside an orchestrator function?

**A.** `var now = DateTime.UtcNow;`
**B.** `var id = Guid.NewGuid();`
**C.** `var result = await context.CallActivityAsync<string>("MyActivity", input);`
**D.** `var data = await httpClient.GetStringAsync("https://api.example.com");`

<details>
<summary>Answer</summary>

**C. `var result = await context.CallActivityAsync<string>("MyActivity", input);`**

Orchestrator functions must be deterministic because they are replayed during orchestration recovery. Using `DateTime.UtcNow` is non-deterministic (use `context.CurrentUtcDateTime` instead). `Guid.NewGuid()` is non-deterministic (use `context.NewGuid()` instead). Direct HTTP calls are I/O operations that should be performed in activity functions, not orchestrators. Only `CallActivityAsync` is correct because it delegates work to an activity function through the durable task framework.
</details>

---

## Question 11: In-Process vs Isolated Worker

Your team is starting a new Azure Functions project with .NET 8. Which development model should you use?

**A.** In-process model with `Microsoft.NET.Sdk.Functions`
**B.** Isolated worker model with `Microsoft.Azure.Functions.Worker`
**C.** Either model -- both fully support .NET 8
**D.** WebJobs SDK directly

<details>
<summary>Answer</summary>

**B. Isolated worker model with `Microsoft.Azure.Functions.Worker`**

The isolated worker model is the recommended approach for all new Azure Functions projects. The in-process model is tied to the Functions runtime version and does not support the latest .NET versions independently. For .NET 8 (and later), the isolated worker model is required. Microsoft has announced the in-process model is on a deprecation path.
</details>

---

## Question 12: Multiple Output Bindings

In the isolated worker model, how do you return data to multiple output bindings from a single function?

**A.** Use multiple `return` statements
**B.** Create a class with properties decorated with output binding attributes
**C.** Use the `ICollector<T>` interface
**D.** Define multiple functions with the same trigger

<details>
<summary>Answer</summary>

**B. Create a class with properties decorated with output binding attributes**

In the isolated worker model, you define a custom class where each property has an output binding attribute (e.g., `[QueueOutput]`, `[BlobOutput]`, `[CosmosDBOutput]`). The function returns an instance of this class. The `HttpResponseData` property does not need an attribute. `ICollector<T>` was used in the in-process model. Multiple return statements are not supported in C#, and defining multiple functions with the same trigger is not how output bindings work.
</details>

---

## Question 13: Function App Storage Requirement

You are creating a new Azure Function app. Which Azure resource is required for all function apps regardless of hosting plan?

**A.** Azure Cosmos DB account
**B.** Azure Storage account
**C.** Azure SQL Database
**D.** Azure Redis Cache

<details>
<summary>Answer</summary>

**B. Azure Storage account**

All Azure Function apps require an Azure Storage account (configured via `AzureWebJobsStorage`). The storage account is used for managing triggers, logging function executions, storing function keys, and coordinating instances (e.g., timer trigger leases, Durable Functions state). For local development, you can use the Azurite storage emulator (`UseDevelopmentStorage=true`).
</details>

---

## Question 14: Durable Functions -- Human Interaction

You need to build a document approval workflow. When a document is submitted, a notification is sent to the approver. The orchestration should wait up to 48 hours for approval. If no response is received within 48 hours, the document should be auto-rejected. Which Durable Functions pattern should you use?

**A.** Function chaining
**B.** Fan-out/fan-in
**C.** Monitor pattern
**D.** Human interaction pattern

<details>
<summary>Answer</summary>

**D. Human interaction pattern**

The human interaction pattern is designed for workflows that require an external event (like a human approval). The orchestrator sends a notification, then waits for an external event with a timeout using `context.WaitForExternalEvent()` combined with `context.CreateTimer()` and `Task.WhenAny()`. If the timer fires before the event is received, the orchestrator can handle the timeout (auto-reject). The monitor pattern is for polling external systems at intervals, not waiting for one-time events.
</details>

---

## Question 15: Scaling Behavior

You have an Azure Function on the Consumption plan triggered by Azure Storage Queue messages. The queue currently has 10,000 messages. How does the function app scale?

**A.** A single instance processes all messages sequentially
**B.** The runtime adds instances based on queue length and message arrival rate, up to 200 instances
**C.** Exactly 10,000 instances are created, one per message
**D.** You must manually configure the number of instances

<details>
<summary>Answer</summary>

**B. The runtime adds instances based on queue length and message arrival rate, up to 200 instances**

On the Consumption plan, the Azure Functions scale controller monitors queue length and the rate of new messages. It gradually adds instances to process the queue, with a maximum of 200 instances. Each instance processes multiple messages (controlled by `batchSize` in host.json, default 16). The scaling is automatic and event-driven -- you do not configure instance counts manually. Scaling is not 1:1 with messages.
</details>

---

## Question (MI-1) --- Identity-Based Service Bus Connection

You want to configure an Azure Function with a Service Bus trigger that uses managed identity instead of a connection string. Which app setting should you configure?

- A) `ServiceBusConnection = "Endpoint=sb://mynamespace.servicebus.windows.net/"`
- B) `ServiceBusConnection__fullyQualifiedNamespace = "mynamespace.servicebus.windows.net"`
- C) `ServiceBusConnection__connectionString = "mynamespace.servicebus.windows.net"`
- D) `ServiceBusConnection__managedIdentity = "true"`

<details>
<summary>Answer</summary>

**B) `ServiceBusConnection__fullyQualifiedNamespace = "mynamespace.servicebus.windows.net"`**

Identity-based connections use the `__fullyQualifiedNamespace` suffix (double underscore) to indicate that the Functions runtime should authenticate using managed identity instead of a connection string. Option A is a partial connection string, not identity-based. Options C and D use incorrect suffixes.

</details>

---

## Question (MI-2) --- Key Vault Reference Syntax

You need to store an API key in Azure Key Vault and reference it from an Azure Function app setting. Which syntax is correct?

- A) `MyApiKey = "keyvault://myvault/secrets/ApiKey"`
- B) `MyApiKey = "@Microsoft.KeyVault(VaultName=myvault;SecretName=ApiKey)"`
- C) `MyApiKey = "${keyvault:myvault:ApiKey}"`
- D) `MyApiKey = "Microsoft.KeyVault.Secret(myvault, ApiKey)"`

<details>
<summary>Answer</summary>

**B) `MyApiKey = "@Microsoft.KeyVault(VaultName=myvault;SecretName=ApiKey)"`**

Key Vault references in Azure Function app settings use the `@Microsoft.KeyVault(...)` syntax. The function app's managed identity must have access to the Key Vault (via access policy or RBAC with Key Vault Secrets User role). The other formats are not valid Key Vault reference syntaxes.

</details>

---

## Question (MI-3) --- AzureWebJobsStorage Identity

You are removing all connection strings from your Azure Function app. What role does the function app's managed identity need on the storage account used for AzureWebJobsStorage?

- A) Storage Blob Data Contributor
- B) Storage Blob Data Owner and Storage Queue Data Contributor
- C) Storage Account Contributor
- D) Reader and Data Access

<details>
<summary>Answer</summary>

**B) Storage Blob Data Owner and Storage Queue Data Contributor**

The AzureWebJobsStorage identity-based connection requires **Storage Blob Data Owner** (not just Contributor, because the runtime needs to manage blob leases) and **Storage Queue Data Contributor** (for internal queue operations). Storage Account Contributor is a management-plane role and does not grant data-plane access. Reader and Data Access is insufficient.

</details>
