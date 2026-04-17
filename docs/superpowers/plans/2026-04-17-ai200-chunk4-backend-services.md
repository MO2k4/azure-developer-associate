# AI-200 Migration — Chunk 4: Backend Services (Service Bus, Event Grid, Azure Functions)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

Goal: Add DLQ patterns to Service Bus, add CloudEvents and Event Domains to Event Grid, and add managed identity patterns to Azure Functions. Update notes, cheat-sheets, practice questions, labs, and code examples where applicable.

---

## Task 2: Service Bus Dead-Letter Queue Update

### Context
Add dead-letter queue patterns to the existing content in `05-backend-services/01-service-bus/`. The existing files already contain Service Bus fundamentals. We are adding depth on DLQ inspection, reprocessing, monitoring, ForwardDeadLetteredMessagesTo, and poison message handling.

### Step 2.1: Append dead-letter sections to `05-backend-services/01-service-bus/notes.md`

- [ ] Append the following section at the end of `05-backend-services/01-service-bus/notes.md` (before any final "Key Points for the Exam" section, or at the end of the file):

```markdown

---

## Dead-Letter Queue Patterns (AI-200 Addition)

### Dead-Letter Queue (DLQ) Architecture

Every Service Bus queue and subscription has an associated dead-letter sub-queue. Dead-lettered messages are stored separately and can be inspected, reprocessed, or discarded.

```
Main Queue/Subscription
  |
  +-- Messages flow in
  |
  +-- Processing failure / TTL expiration / filter exception
  |
  +-- Dead-Letter Sub-Queue ($deadletterqueue)
        |
        +-- DeadLetterReason property
        +-- DeadLetterErrorDescription property
        +-- Original message properties preserved
```

### Dead-Letter Reasons

| Reason | Trigger | Configuration |
|--------|---------|--------------|
| **MaxDeliveryCountExceeded** | Message abandoned/unlocked more than MaxDeliveryCount times | Queue property: `MaxDeliveryCount` (default: 10) |
| **TTLExpiredException** | Message TimeToLive expired | Queue property: `EnableDeadLetteringOnMessageExpiration` must be `true` |
| **HeaderSizeExceeded** | Message headers exceed 64 KB limit | N/A --- automatic |
| **FilterEvaluationException** | Subscription filter throws an error evaluating the message | N/A --- automatic for topic subscriptions |
| **Application dead-lettering** | Code explicitly calls `DeadLetterAsync()` with custom reason | Application code decision |

**Exam tip:** Dead-lettering on TTL expiration is **not enabled by default**. You must set `EnableDeadLetteringOnMessageExpiration = true` on the queue or subscription. Without this, expired messages are simply discarded.

### DLQ Message Properties

Dead-lettered messages retain all original properties plus:

| Property | Description |
|----------|-------------|
| `DeadLetterReason` | Why the message was dead-lettered (e.g., "MaxDeliveryCountExceeded") |
| `DeadLetterErrorDescription` | Additional error details |
| `DeadLetterSource` | The original entity path (e.g., "myqueue" or "mytopic/subscriptions/mysub") |
| `EnqueuedTimeUtc` | Original enqueue time (preserved) |
| `SequenceNumber` | Original sequence number (preserved) |

### DLQ Paths

| Entity | DLQ Path |
|--------|----------|
| Queue | `<queue-name>/$deadletterqueue` |
| Subscription | `<topic-name>/subscriptions/<subscription-name>/$deadletterqueue` |

### ForwardDeadLetteredMessagesTo

Automatically forward dead-lettered messages from one entity to another queue or topic:

```csharp
// Set up auto-forwarding of dead-lettered messages to a central DLQ processing queue
var options = new CreateQueueOptions("order-queue")
{
    ForwardDeadLetteredMessagesTo = "dlq-processing-queue",
    MaxDeliveryCount = 5
};
```

**Key constraints:**
- Source and destination must be in the **same namespace**
- The destination entity must exist before configuring forwarding
- Creates a centralized dead-letter processing pattern --- all DLQ messages from multiple queues flow to one processing queue

### Inspecting Dead-Letter Messages

```csharp
// Create a receiver for the dead-letter sub-queue
var client = new ServiceBusClient(connectionString);
var dlqReceiver = client.CreateReceiver("order-queue",
    new ServiceBusReceiverOptions { SubQueue = SubQueue.DeadLetter });

// Peek at dead-letter messages without removing them
var peekedMessages = await dlqReceiver.PeekMessagesAsync(maxMessages: 10);

foreach (var msg in peekedMessages)
{
    Console.WriteLine($"MessageId: {msg.MessageId}");
    Console.WriteLine($"DeadLetterReason: {msg.DeadLetterReason}");
    Console.WriteLine($"DeadLetterErrorDescription: {msg.DeadLetterErrorDescription}");
    Console.WriteLine($"DeadLetterSource: {msg.DeadLetterSource}");
    Console.WriteLine($"Original EnqueuedTime: {msg.EnqueuedTime}");
    Console.WriteLine($"Body: {msg.Body}");
    Console.WriteLine("---");
}
```

### Reprocessing Dead-Letter Messages

Pattern: Read from DLQ, fix the issue, re-send to the original queue.

```csharp
var dlqReceiver = client.CreateReceiver("order-queue",
    new ServiceBusReceiverOptions { SubQueue = SubQueue.DeadLetter });
var sender = client.CreateSender("order-queue");

// Receive and reprocess dead-lettered messages
var dlqMessage = await dlqReceiver.ReceiveMessageAsync(TimeSpan.FromSeconds(5));
if (dlqMessage != null)
{
    // Create a new message with the original body (cannot re-send the received message directly)
    var reprocessedMessage = new ServiceBusMessage(dlqMessage.Body)
    {
        MessageId = dlqMessage.MessageId,
        ContentType = dlqMessage.ContentType,
        Subject = dlqMessage.Subject,
        CorrelationId = dlqMessage.CorrelationId
    };

    // Copy application properties
    foreach (var prop in dlqMessage.ApplicationProperties)
    {
        reprocessedMessage.ApplicationProperties.Add(prop.Key, prop.Value);
    }

    // Re-send to the original queue
    await sender.SendMessageAsync(reprocessedMessage);

    // Complete the DLQ message (removes it from the DLQ)
    await dlqReceiver.CompleteAsync(dlqMessage);

    Console.WriteLine($"Reprocessed message {dlqMessage.MessageId}");
}
```

### Poison Message Handling Strategy

1. **Set appropriate MaxDeliveryCount** --- balance between retry tolerance and fast failure detection (default: 10, common production: 3-5)
2. **Enable dead-lettering on TTL expiration** for queues with time-sensitive messages
3. **Use ForwardDeadLetteredMessagesTo** to centralize DLQ processing across multiple queues
4. **Monitor DLQ depth** with Azure Monitor metrics (`DeadletteredMessages` metric)
5. **Alert on DLQ messages** --- create a metric alert when `DeadletteredMessages > 0`
6. **Implement a DLQ processor** --- a background service or Azure Function that inspects, logs, and either reprocesses or archives dead-lettered messages

### Monitoring Dead-Letter Queues

```bash
# Check dead-letter message count via CLI
az servicebus queue show --resource-group myRG \
  --namespace-name mySBNamespace --name order-queue \
  --query "countDetails.deadLetterMessageCount"

# Monitor with Azure Monitor metric
# Metric: DeadletteredMessages (on the queue entity)
# Aggregation: Total
# Alert threshold: > 0
```
```

### Step 2.2: Append DLQ commands to `05-backend-services/01-service-bus/cheat-sheet.md`

- [ ] Append the following section at the end of `05-backend-services/01-service-bus/cheat-sheet.md`:

```markdown

---

## Dead-Letter Queue --- Quick Reference

### CLI Commands

```bash
# Check dead-letter count on a queue
az servicebus queue show --resource-group myRG \
  --namespace-name myNS --name myqueue \
  --query "countDetails.deadLetterMessageCount"

# Check dead-letter count on a subscription
az servicebus topic subscription show --resource-group myRG \
  --namespace-name myNS --topic-name mytopic --name mysub \
  --query "countDetails.deadLetterMessageCount"

# Create a queue with dead-letter on expiration and custom MaxDeliveryCount
az servicebus queue create --resource-group myRG \
  --namespace-name myNS --name myqueue \
  --dead-letter-on-filter-exceptions true \
  --enable-dead-lettering-on-message-expiration true \
  --max-delivery-count 5

# Create a queue with ForwardDeadLetteredMessagesTo
az servicebus queue create --resource-group myRG \
  --namespace-name myNS --name myqueue \
  --forward-dead-lettered-messages-to dlq-processor-queue
```

### DLQ Paths

| Entity | DLQ Path |
|--------|----------|
| Queue | `<queue>/$deadletterqueue` |
| Subscription | `<topic>/subscriptions/<sub>/$deadletterqueue` |

### DLQ Properties on Dead-Lettered Messages

| Property | Description |
|----------|-------------|
| `DeadLetterReason` | Reason string (e.g., "MaxDeliveryCountExceeded") |
| `DeadLetterErrorDescription` | Error details |
| `DeadLetterSource` | Original queue/subscription path |

### DLQ Gotchas

1. **DLQ messages do NOT expire** --- they stay until explicitly consumed or the namespace is deleted.
2. **Dead-lettering on TTL expiration must be enabled explicitly** --- `EnableDeadLetteringOnMessageExpiration = true`.
3. **ForwardDeadLetteredMessagesTo** requires source and destination in the **same namespace**.
4. **MaxDeliveryCount default is 10** --- consider lowering to 3-5 for faster failure detection.
5. **You cannot re-send a received DLQ message directly** --- create a new `ServiceBusMessage` from the body and properties.
```

### Step 2.3: Append DLQ questions to `05-backend-services/01-service-bus/practice-questions.md`

- [ ] Append the following questions at the end of `05-backend-services/01-service-bus/practice-questions.md`:

```markdown

---

## Question (DLQ-1) --- Dead-Letter on Expiration

You have a Service Bus queue with a default message TTL of 5 minutes. Messages that expire should be moved to the dead-letter queue for investigation. After deploying, you discover expired messages are being discarded instead. What is the issue?

- A) The queue tier is Basic, which does not support dead-lettering
- B) EnableDeadLetteringOnMessageExpiration is not set to true
- C) The dead-letter queue has not been created manually
- D) The MaxDeliveryCount is set too high

<details>
<summary>Answer</summary>

**B) EnableDeadLetteringOnMessageExpiration is not set to true**

Dead-lettering on TTL expiration is not enabled by default. You must explicitly set `EnableDeadLetteringOnMessageExpiration = true` on the queue. Without this setting, expired messages are simply discarded. The dead-letter sub-queue is created automatically (no manual creation needed). MaxDeliveryCount affects abandon-based dead-lettering, not TTL-based.

</details>

---

## Question (DLQ-2) --- ForwardDeadLetteredMessagesTo

You want to centralize dead-letter processing by forwarding DLQ messages from multiple queues to a single processing queue. Which constraint applies?

- A) The processing queue must be in a different namespace for isolation
- B) The source queue and destination must be in the same namespace
- C) ForwardDeadLetteredMessagesTo only works with topics, not queues
- D) The feature requires Premium tier

<details>
<summary>Answer</summary>

**B) The source queue and destination must be in the same namespace**

`ForwardDeadLetteredMessagesTo` requires the source and destination entities to be in the same Service Bus namespace. It works with both queues and subscriptions as sources, and queues or topics as destinations. It is available on Standard and Premium tiers.

</details>

---

## Question (DLQ-3) --- DLQ Message Lifetime

A message is moved to the dead-letter queue after exceeding MaxDeliveryCount. How long does the message remain in the dead-letter queue?

- A) It expires after the original message TTL
- B) It expires after the queue's default TTL
- C) It remains indefinitely until explicitly consumed or deleted
- D) It expires after 14 days

<details>
<summary>Answer</summary>

**C) It remains indefinitely until explicitly consumed or deleted**

Messages in the dead-letter queue do not expire. They remain there until an application reads and completes them, or until the namespace is deleted. This is important for monitoring --- unprocessed DLQ messages accumulate and should be actively managed.

</details>
```

### Step 2.4: Append DLQ lab to `05-backend-services/01-service-bus/hands-on-lab.md`

- [ ] Append the following lab section at the end of `05-backend-services/01-service-bus/hands-on-lab.md` (before any Cleanup section):

```markdown

---

## Lab: Dead-Letter Queue Inspection and Reprocessing

### Objective

Trigger dead-lettering by exceeding MaxDeliveryCount, inspect the dead-lettered message, and reprocess it.

### Step DLQ.1: Create a Queue with Low MaxDeliveryCount

```bash
az servicebus queue create --resource-group $RESOURCE_GROUP \
  --namespace-name $SB_NAMESPACE --name dlq-demo-queue \
  --max-delivery-count 3 \
  --enable-dead-lettering-on-message-expiration true
```

### Step DLQ.2: Send a Test Message

```bash
az servicebus queue send --resource-group $RESOURCE_GROUP \
  --namespace-name $SB_NAMESPACE --queue-name dlq-demo-queue \
  --body "Test message for DLQ demo"
```

### Step DLQ.3: Abandon the Message 3 Times (Triggers DLQ)

```csharp
var client = new ServiceBusClient(connectionString);
var receiver = client.CreateReceiver("dlq-demo-queue");

// Abandon 3 times to trigger dead-lettering (MaxDeliveryCount = 3)
for (int i = 1; i <= 3; i++)
{
    var msg = await receiver.ReceiveMessageAsync(TimeSpan.FromSeconds(5));
    if (msg != null)
    {
        await receiver.AbandonMessageAsync(msg);
        Console.WriteLine($"Abandoned attempt {i}, DeliveryCount: {msg.DeliveryCount}");
    }
}
```

**Expected output:**
```
Abandoned attempt 1, DeliveryCount: 1
Abandoned attempt 2, DeliveryCount: 2
Abandoned attempt 3, DeliveryCount: 3
```

### Step DLQ.4: Inspect the Dead-Letter Queue

```csharp
var dlqReceiver = client.CreateReceiver("dlq-demo-queue",
    new ServiceBusReceiverOptions { SubQueue = SubQueue.DeadLetter });

var dlqMsg = await dlqReceiver.PeekMessageAsync();
Console.WriteLine($"Dead-lettered message found:");
Console.WriteLine($"  MessageId: {dlqMsg.MessageId}");
Console.WriteLine($"  DeadLetterReason: {dlqMsg.DeadLetterReason}");
Console.WriteLine($"  Body: {dlqMsg.Body}");
```

**Expected output:**
```
Dead-lettered message found:
  MessageId: <guid>
  DeadLetterReason: MaxDeliveryCountExceeded
  Body: Test message for DLQ demo
```

### Step DLQ.5: Verify DLQ Count via CLI

```bash
az servicebus queue show --resource-group $RESOURCE_GROUP \
  --namespace-name $SB_NAMESPACE --name dlq-demo-queue \
  --query "countDetails.deadLetterMessageCount"
```

**Expected output:**
```
1
```
```

### Step 2.5: Commit Service Bus DLQ update

- [ ] Stage and commit all modified files in `05-backend-services/01-service-bus/`:
  ```
  git add 05-backend-services/01-service-bus/
  git commit -m "Add dead-letter queue patterns to Service Bus content (AI-200 chunk 4)"
  ```

## Task 3: Event Grid CloudEvents Update

### Context
Add CloudEvents v1.0 depth to the existing Event Grid content in `05-backend-services/02-event-grid/`. The existing content already has the CloudEvents schema structure. We are adding comparison depth, event domains, and delivery with identity.

### Step 3.1: Append CloudEvents sections to `05-backend-services/02-event-grid/notes.md`

- [ ] Append the following section at the end of `05-backend-services/02-event-grid/notes.md` (before any final summary section):

```markdown

---

## CloudEvents v1.0 Deep Dive (AI-200 Addition)

### CloudEvents Standard

CloudEvents is a specification from the Cloud Native Computing Foundation (CNCF) that provides a common way to describe event data. It is the preferred schema for interoperability across cloud providers and services.

### CloudEvents Required Attributes

Every CloudEvents message MUST contain these attributes:

| Attribute | Type | Description | Example |
|-----------|------|-------------|---------|
| `specversion` | String | CloudEvents spec version (always "1.0") | `"1.0"` |
| `id` | String | Unique identifier for the event | `"A234-1234-1234"` |
| `source` | URI-reference | Context origin of the event | `"/myapp/orders"` |
| `type` | String | Type of event | `"com.myapp.order.created"` |

### CloudEvents Optional Attributes

| Attribute | Type | Description |
|-----------|------|-------------|
| `datacontenttype` | String | Content type of the data (e.g., `"application/json"`) |
| `dataschema` | URI | Schema that the data adheres to |
| `subject` | String | Subject of the event in context of the source |
| `time` | Timestamp | When the event occurred (RFC 3339) |

### CloudEvents vs EventGridEvent Schema Comparison

| Field | CloudEvents | EventGridEvent |
|-------|------------|---------------|
| Schema version | `specversion: "1.0"` | `metadataVersion: "1"` |
| Event identity | `id` | `id` |
| Source/origin | `source` (URI) | `topic` (resource path) |
| Event type | `type` | `eventType` |
| Time | `time` | `eventTime` |
| Subject | `subject` | `subject` |
| Payload | `data` | `data` |
| Content type | `datacontenttype` | N/A (always JSON) |
| Data version | `dataschema` | `dataVersion` |
| Metadata version | N/A (part of spec) | `metadataVersion` |

### Key Differences for the Exam

1. **Source vs topic**: CloudEvents uses `source` (any URI); EventGridEvent uses `topic` (Azure resource path).
2. **Type naming**: CloudEvents encourages reverse-DNS (`com.myapp.order.created`); EventGridEvent uses dot-separated Microsoft format (`Microsoft.Storage.BlobCreated`).
3. **Content type**: CloudEvents includes `datacontenttype`; EventGridEvent assumes JSON.
4. **Extensibility**: CloudEvents supports extension attributes (custom key-value pairs at the top level); EventGridEvent uses `data` for all custom fields.

### Publishing with CloudEvents Schema

When creating a custom topic, specify the input schema:

```bash
# Create a custom topic with CloudEvents input schema
az eventgrid topic create --name my-topic --resource-group myRG \
  --location eastus --input-schema cloudeventschemav1_0
```

Publishing to a CloudEvents topic:

```bash
# Publish a CloudEvents event
curl -X POST "https://my-topic.eastus-1.eventgrid.azure.net/api/events" \
  -H "Content-Type: application/cloudevents+json" \
  -H "aeg-sas-key: <key>" \
  -d '{
    "specversion": "1.0",
    "id": "event-001",
    "source": "/myapp/orders",
    "type": "com.myapp.order.created",
    "time": "2026-01-15T10:00:00Z",
    "datacontenttype": "application/json",
    "data": {
      "orderId": "ORD-123",
      "amount": 99.99
    }
  }'
```

### Input/Output Schema Mapping

Event Grid can transform between schemas:
- **Input schema**: What publishers send (set when creating the topic)
- **Output schema**: What subscribers receive (set per subscription, can differ from input)

| Input Schema | Output Schema Options |
|-------------|---------------------|
| EventGridEvent | EventGridEvent, CloudEvents, Custom |
| CloudEvents | EventGridEvent, CloudEvents, Custom |
| Custom | EventGridEvent, CloudEvents, Custom |

**Exam tip:** A single topic can serve subscribers expecting different schemas. The input schema is fixed at topic creation; output schema is configured per subscription.

### Event Domains for Multi-Tenant Scenarios

Event domains group up to **100,000 topics** under a single management endpoint:

```bash
# Create an event domain
az eventgrid domain create --name my-domain --resource-group myRG --location eastus

# Publish to a specific topic within the domain
curl -X POST "https://my-domain.eastus-1.eventgrid.azure.net/api/events" \
  -H "aeg-sas-key: <key>" \
  -H "Content-Type: application/json" \
  -d '[{
    "id": "event-001",
    "topic": "tenant-A",
    "eventType": "Order.Created",
    "subject": "/orders/ORD-123",
    "data": { "orderId": "ORD-123" },
    "dataVersion": "1.0",
    "eventTime": "2026-01-15T10:00:00Z"
  }]'
```

**Key points:**
- Each tenant gets their own topic within the domain
- Subscribers create subscriptions on individual domain topics
- Single endpoint and access key for all topics
- Azure RBAC can be applied per domain topic for tenant isolation

### Delivery with Managed Identity

Event Grid can use a managed identity to authenticate when delivering events to destinations:

```bash
# Enable system-assigned identity on a custom topic
az eventgrid topic update --name my-topic --resource-group myRG \
  --identity systemassigned

# Create subscription with identity-based delivery to Service Bus
az eventgrid event-subscription create \
  --name my-sub --source-resource-id "/subscriptions/.../topics/my-topic" \
  --endpoint-type servicebusqueue \
  --endpoint "/subscriptions/.../resourceGroups/.../providers/Microsoft.ServiceBus/namespaces/myNS/queues/myqueue" \
  --delivery-identity-endpoint-type servicebusqueue \
  --delivery-identity systemassigned
```

**Supported destinations for identity-based delivery:**
- Service Bus queues and topics
- Event Hubs
- Storage queues
- Azure Functions (via webhook with AAD)

**Exam tip:** Using managed identity for delivery eliminates the need to manage access keys in the subscription configuration. The identity must have the appropriate role on the destination resource (e.g., Azure Service Bus Data Sender).
```

### Step 3.2: Append CloudEvents commands to `05-backend-services/02-event-grid/cheat-sheet.md`

- [ ] Append the following section at the end of `05-backend-services/02-event-grid/cheat-sheet.md`:

```markdown

---

## CloudEvents & Event Domains --- Quick Reference

### CloudEvents Required Fields

| Field | Required | Description |
|-------|----------|-------------|
| `specversion` | Yes | Always `"1.0"` |
| `id` | Yes | Unique event ID |
| `source` | Yes | Origin URI |
| `type` | Yes | Event type (reverse-DNS convention) |

### Schema Mapping Cheat Sheet

| CloudEvents | EventGridEvent | Notes |
|------------|---------------|-------|
| `source` | `topic` | URI vs resource path |
| `type` | `eventType` | Reverse-DNS vs dot-separated |
| `time` | `eventTime` | Both RFC 3339 |
| `specversion` | `metadataVersion` | "1.0" vs "1" |
| `datacontenttype` | N/A | CloudEvents only |
| `dataschema` | `dataVersion` | URI vs string |

### CLI Commands for CloudEvents

```bash
# Create topic with CloudEvents input schema
az eventgrid topic create --name mytopic --resource-group myRG \
  --location eastus --input-schema cloudeventschemav1_0

# Create event domain
az eventgrid domain create --name mydomain --resource-group myRG --location eastus

# Enable managed identity on topic
az eventgrid topic update --name mytopic --resource-group myRG \
  --identity systemassigned
```

### Event Domain Limits

| Limit | Value |
|-------|-------|
| Topics per domain | 100,000 |
| Subscriptions per domain topic | 500 |
| Domain-scope subscriptions | 50 |

### CloudEvents Gotchas

1. **Input schema is set at topic creation** and cannot be changed.
2. **Output schema is set per subscription** and can differ from input schema.
3. **CloudEvents HTTP header**: `Content-Type: application/cloudevents+json` for structured mode.
4. **Event domains**: all topics share one endpoint and access key set.
5. **Managed identity delivery** requires the identity to have the correct role on the destination.
```

### Step 3.3: Append CloudEvents questions to `05-backend-services/02-event-grid/practice-questions.md`

- [ ] Append the following questions at the end of `05-backend-services/02-event-grid/practice-questions.md`:

```markdown

---

## Question (CE-1) --- CloudEvents Required Fields

You are publishing events to an Event Grid custom topic configured with CloudEvents v1.0 input schema. Which attribute is required in every CloudEvents message?

- A) datacontenttype
- B) subject
- C) source
- D) time

<details>
<summary>Answer</summary>

**C) source**

The four required CloudEvents attributes are: `specversion`, `id`, `source`, and `type`. All other attributes (`datacontenttype`, `subject`, `time`, `dataschema`) are optional. The `source` attribute identifies the context in which the event happened.

</details>

---

## Question (CE-2) --- Schema Mapping

A publisher sends events in CloudEvents format. A subscriber needs events in EventGridEvent format. How should you configure this?

- A) Configure the custom topic to output EventGridEvent schema
- B) Configure the event subscription to use EventGridEvent output schema
- C) Create a separate topic with EventGridEvent input schema
- D) Schema mapping is not supported between CloudEvents and EventGridEvent

<details>
<summary>Answer</summary>

**B) Configure the event subscription to use EventGridEvent output schema**

Output schema is configured per subscription, not per topic. Event Grid automatically maps between CloudEvents and EventGridEvent schemas. This allows a single topic to serve subscribers expecting different formats. The input schema is set at topic creation; the output schema is set per subscription.

</details>

---

## Question (CE-3) --- Event Domains

You need to route events for 50,000 tenants, each with independent subscribers. What is the most efficient Event Grid construct?

- A) Create 50,000 custom topics
- B) Use a single event domain with up to 100,000 domain topics
- C) Use a single custom topic with 50,000 event subscriptions
- D) Use Event Hubs partitions for tenant isolation

<details>
<summary>Answer</summary>

**B) Use a single event domain with up to 100,000 domain topics**

Event domains are designed for multi-tenant scenarios. A single domain can contain up to 100,000 topics, each with their own subscriptions. This provides a single management endpoint while maintaining per-tenant isolation. Creating 50,000 individual custom topics would be a management burden. A single topic with 50,000 subscriptions would not provide per-tenant filtering.

</details>
```

### Step 3.4: Commit Event Grid CloudEvents update

- [ ] Stage and commit all modified files in `05-backend-services/02-event-grid/`:
  ```
  git add 05-backend-services/02-event-grid/
  git commit -m "Add CloudEvents v1.0 depth and event domains to Event Grid content (AI-200 chunk 4)"
  ```

## Task 4: Azure Functions Managed Identity Update

### Context
Add managed identity and identity-based connection sections to the existing Azure Functions content in `05-backend-services/03-azure-functions/`. The existing files cover triggers, bindings, and hosting plans. We are adding identity-based connections (removing connection strings), Key Vault references, and managed identity trigger examples.

### Step 4.1: Append managed identity sections to `05-backend-services/03-azure-functions/notes.md`

- [ ] Append the following section at the end of `05-backend-services/03-azure-functions/notes.md`:

```markdown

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
```

### Step 4.2: Append identity commands to `05-backend-services/03-azure-functions/cheat-sheet.md`

- [ ] Append the following section at the end of `05-backend-services/03-azure-functions/cheat-sheet.md`:

```markdown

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
```

### Step 4.3: Append identity questions to `05-backend-services/03-azure-functions/practice-questions.md`

- [ ] Append the following questions at the end of `05-backend-services/03-azure-functions/practice-questions.md`:

```markdown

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
```

### Step 4.4: Commit Azure Functions managed identity update

- [ ] Stage and commit all modified files in `05-backend-services/03-azure-functions/`:
  ```
  git add 05-backend-services/03-azure-functions/
  git commit -m "Add managed identity and Key Vault reference patterns to Azure Functions (AI-200 chunk 4)"
  ```