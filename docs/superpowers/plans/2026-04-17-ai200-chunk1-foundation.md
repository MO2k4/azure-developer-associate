# AI-200 Migration — Chunk 1: Foundation

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Restructure the repo from AZ-204 to AI-200 layout — archive removed content, create new directory structure, migrate existing content, write transition article, rewrite root README.

**Architecture:** Git mv for moves (preserves history), manual split for files containing mixed content (event-based-solutions, auth, secure-solutions), new placeholder READMEs for topics filled in by later chunks.

**Tech Stack:** Git, Markdown

**Dependencies:** None (this is the foundation chunk)

**Produces:** A navigable AI-200 study guide structure with all existing content in new locations and placeholder READMEs for new topics.

---

## Block 1: Create Archive Structure and Move Archived Content

### Task 1.1: Create archive directory structure

- [ ] Run:
```bash
cd /Users/martino/Work/github/azure-developer-associate
mkdir -p archive/az-204/01-api-management
mkdir -p archive/az-204/02-blob-storage
mkdir -p archive/az-204/02-event-hubs
mkdir -p archive/az-204/03-graph-and-sas
```

### Task 1.2: Move API Management to archive

- [ ] Run:
```bash
cd /Users/martino/Work/github/azure-developer-associate
git mv 05-connect-consume-services/01-api-management/README.md archive/az-204/01-api-management/README.md
git mv 05-connect-consume-services/01-api-management/notes.md archive/az-204/01-api-management/notes.md
git mv 05-connect-consume-services/01-api-management/cheat-sheet.md archive/az-204/01-api-management/cheat-sheet.md
git mv 05-connect-consume-services/01-api-management/practice-questions.md archive/az-204/01-api-management/practice-questions.md
git mv 05-connect-consume-services/01-api-management/hands-on-lab.md archive/az-204/01-api-management/hands-on-lab.md
git mv 05-connect-consume-services/01-api-management/code-examples archive/az-204/01-api-management/code-examples
```

### Task 1.3: Move Blob Storage to archive

- [ ] Run:
```bash
cd /Users/martino/Work/github/azure-developer-associate
git mv 02-azure-storage/02-blob-storage/README.md archive/az-204/02-blob-storage/README.md
git mv 02-azure-storage/02-blob-storage/notes.md archive/az-204/02-blob-storage/notes.md
git mv 02-azure-storage/02-blob-storage/cheat-sheet.md archive/az-204/02-blob-storage/cheat-sheet.md
git mv 02-azure-storage/02-blob-storage/practice-questions.md archive/az-204/02-blob-storage/practice-questions.md
git mv 02-azure-storage/02-blob-storage/hands-on-lab.md archive/az-204/02-blob-storage/hands-on-lab.md
git mv 02-azure-storage/02-blob-storage/code-examples archive/az-204/02-blob-storage/code-examples
```

### Task 1.4: Write archive README

- [ ] Create `archive/az-204/README.md` with the following content:

```markdown
# AZ-204 Archive

These materials were part of the original **AZ-204: Developing Solutions for Microsoft Azure** study guide. They cover topics that are **not included** in the AI-200 exam and have been archived here for reference.

Microsoft is retiring the AZ-204 certification on **August 31, 2026**. The replacement certification is **AI-200: Azure AI Cloud Developer Associate**.

## Archived Topics

| Directory | Original Location | Why Archived |
|-----------|-------------------|--------------|
| [01-api-management/](01-api-management/) | `05-connect-consume-services/01-api-management/` | API Management is not in the AI-200 skill set |
| [02-blob-storage/](02-blob-storage/) | `02-azure-storage/02-blob-storage/` | Blob Storage SDK is not directly tested in AI-200 |
| [02-event-hubs/](02-event-hubs/) | `05-connect-consume-services/02-event-based-solutions/` (Event Hubs portion) | Event Hubs is not in the AI-200 skill set |
| [03-graph-and-sas/](03-graph-and-sas/) | `03-azure-security/01-authentication-authorization/` (Graph + SAS portions) | Microsoft Graph and SAS tokens are not in the AI-200 skill set |

## Using These Materials

These notes remain accurate for the AZ-204 exam until its retirement date. If you are still preparing for AZ-204, these materials are fully usable. If you are studying for AI-200, you can safely skip this directory.

## See Also

- [Transition article: AZ-204 to AI-200](../../docs/az204-to-ai200-transition.md) -- what changed and why
- [AI-200 Study Guide (root README)](../../README.md) -- the main study guide
```

---

## Block 2: Split Event-Based Solutions (Event Grid vs Event Hubs)

The file `05-connect-consume-services/02-event-based-solutions/` contains both Event Grid and Event Hubs content. Event Grid stays (goes to `05-backend-services/02-event-grid/`). Event Hubs goes to `archive/az-204/02-event-hubs/`.

### Task 2.1: Create Event Hubs archive notes.md

- [ ] Create `archive/az-204/02-event-hubs/notes.md` with the Event Hubs sections extracted from the original `notes.md`. Content:

```markdown
# Azure Event Hubs -- Study Notes (Archived from AZ-204)

> **Archive notice:** This content was extracted from the AZ-204 event-based solutions module. Event Hubs is not part of the AI-200 exam scope.

## 1. Events vs Messages

Understanding the distinction is fundamental for choosing the right Azure service.

### Events

- **Lightweight notification** that something happened (a state change)
- The publisher has **no expectation** about how the event is handled
- The event contains information **about what happened**, but not necessarily the full data
- Examples: "A blob was created," "A VM was deallocated"
- **Fire-and-forget** model
- Consumers decide independently what to do (or nothing at all)

### Messages

- **Raw data** produced by one service to be consumed or stored by another
- The publisher has an **expectation** that the consumer processes the message
- Contains the **actual data** needed for processing (e.g., an order to fulfill)
- Often involves a **contract** between publisher and consumer
- Examples: "Process this order," "Send this email"

---

## 2. Azure Event Hubs

Azure Event Hubs is a big-data streaming platform and event ingestion service, capable of receiving and processing millions of events per second.

### 2.1 Core Concepts

- **Namespace** -- A management container (like a cluster) for one or more event hubs. Provides DNS-integrated network endpoints.
- **Event Hub** -- A specific event stream within a namespace (analogous to a Kafka topic). Contains one or more partitions.
- **Partitions** -- Ordered sequences of events held in an event hub. Enable parallel processing. Events are kept for a configurable retention period (1-90 days depending on tier).
- **Consumer Groups** -- A view (state, position, or offset) of an entire event hub. Enable multiple consuming applications to read the stream independently at their own pace. Default consumer group: `$Default`. Maximum 5 consumer groups on Basic tier, 20 on Standard, 100 on Premium/Dedicated.
- **Event Publishers/Producers** -- Any entity that sends data to an event hub. Can publish using AMQP 1.0, HTTPS, or Apache Kafka protocol.
- **Event Consumers/Receivers** -- Any entity that reads event data from an event hub. All consumers connect via AMQP 1.0 session.

### 2.2 Partitions

- Number of partitions is specified at creation (1-32 for Standard, up to 2000 for Dedicated)
- **Cannot be changed** after creation on Standard tier (can scale on Premium/Dedicated)
- Events within a partition are ordered; across partitions, no global ordering is guaranteed
- Each partition has its own sequence of offsets

**Partition key strategy:**
- If you specify a **partition key**, events with the same key are sent to the same partition
- Use partition keys when ordering matters for a subset of events (e.g., all events for a specific device or user)
- If no partition key is specified, events are distributed **round-robin** across partitions
- Direct partition addressing is possible but not recommended for most scenarios

### 2.3 Event Hubs Capture

Automatically captures streaming data to **Azure Blob Storage** or **Azure Data Lake Storage**.

Key characteristics:
- Captured in **Apache Avro** format (compact binary with inline JSON schema)
- Configurable by **time window** (1-15 minutes) and **size window** (10-500 MB)
- Works with any partition count
- No administrative overhead -- fully managed
- Naming convention: `{Namespace}/{EventHub}/{PartitionId}/{Year}/{Month}/{Day}/{Hour}/{Minute}/{Second}`

**Use case:** Long-term event archival, batch analytics, cold-path processing.

### 2.4 Scaling: Throughput, Processing, and Capacity Units

| Feature | Standard | Premium | Dedicated |
|---------|----------|---------|-----------|
| Scaling unit | Throughput Units (TU) | Processing Units (PU) | Capacity Units (CU) |
| Ingress per unit | 1 MB/s or 1000 events/s | None (elastic) | ~100 TU equivalent |
| Egress per unit | 2 MB/s or 4096 events/s | None (elastic) | ~200 TU equivalent |
| Max units | 40 TU (can request more) | 16 PU | 20 CU |
| Auto-inflate | Yes (TU) | Built-in | N/A |
| Partitions per EH | Up to 32 | Up to 100 | Up to 2000 |
| Message size | 1 MB | 1 MB (configurable to 16 MB) | 1 MB (configurable to 20 MB) |
| Retention | 1-7 days | 1-90 days | 1-90 days |

**Auto-inflate** (Standard tier): Automatically scales throughput units up to a configured maximum. Prevents throttling without manual intervention.

### 2.5 Event Hubs SDK (.NET)

The `Azure.Messaging.EventHubs` NuGet package provides the core SDK classes.

#### EventHubProducerClient

- Publishes events to an event hub
- Create batches using `CreateBatchAsync()`
- Send batches using `SendAsync()`
- Supports partition key via `CreateBatchAsync(new CreateBatchOptions { PartitionKey = "key" })`

#### EventHubConsumerClient

- Reads events from an event hub
- Low-level consumer -- reads from specific partitions
- Useful for diagnostics and simple scenarios
- Not recommended for production workloads (use EventProcessorClient instead)

#### EventProcessorClient

- From `Azure.Messaging.EventHubs.Processor` package
- Production-grade consumer with load balancing across partitions
- Requires an **Azure Blob Storage** container for checkpointing
- Automatically distributes partition ownership among instances
- Provides `ProcessEventAsync` and `ProcessErrorAsync` event handlers

### 2.6 Checkpointing and Offset Management

- An **offset** marks the position of an event within a partition
- **Checkpointing** is the process by which a consumer marks its position in a partition's event stream
- Checkpoints are stored in Azure Blob Storage (when using EventProcessorClient)
- Responsibility of the **consumer** to checkpoint
- If a consumer restarts, it resumes from the last checkpointed offset
- If no checkpoint exists, the consumer starts from the beginning or end of the partition (configurable)
- **Best practice:** Don't checkpoint after every event -- do it periodically (e.g., every N events or every T seconds) to balance reliability with performance

### 2.7 Event Hubs for Apache Kafka

- Event Hubs provides a **Kafka-compatible endpoint** (Standard tier and above)
- Kafka applications can connect to Event Hubs without code changes -- only config changes
- Supports Kafka protocol 1.0 and later
- Topic maps to Event Hub, Consumer Group maps to Consumer Group
- No need to run your own Kafka clusters
- Does NOT support Kafka Streams; use Azure Stream Analytics or Azure Functions instead

### 2.8 Schema Registry

- Centralized schema management for Event Hubs
- Stores schemas in **Avro**, **JSON**, or **custom** formats
- Provides namespace-level grouping of schemas with Schema Groups
- Supports compatibility modes: None, Backward, Forward, Full
- Integrated with Kafka and Event Hubs SDKs via serializers
- Producers and consumers can validate data against schemas at runtime

---

## 3. Event Grid vs Event Hubs vs Service Bus -- Comparison

| Feature | Event Grid | Event Hubs | Service Bus |
|---------|-----------|------------|-------------|
| **Type** | Event distribution | Event streaming / ingestion | Enterprise messaging |
| **Protocol** | HTTP/HTTPS, MQTT | AMQP, HTTPS, Kafka | AMQP, HTTPS |
| **Pattern** | Reactive (pub/sub) | Big data pipeline | Command / transactional |
| **Message size** | 1 MB (64 KB for EventGridEvent) | 1 MB (up to 20 MB Dedicated) | 256 KB (Standard), 100 MB (Premium) |
| **Delivery** | At-least-once | At-least-once | At-least-once, at-most-once |
| **Ordering** | No guarantee | Per partition | FIFO (sessions) |
| **Throughput** | 10M events/sec/topic | Millions/sec | Thousands/sec |
| **Consumer model** | Push (webhook, Functions) | Pull (consumer client) | Pull (receiver client) |
| **Retention** | 24 hours (retry) | 1-90 days | Until consumed |
| **Dead-lettering** | Yes (Blob Storage) | No (use Capture) | Yes (built-in sub-queue) |
| **Use case** | React to state changes | Telemetry/log streaming | Order processing, workflows |
| **Pricing model** | Per operation | Per TU/PU/CU + ingress | Per operation + message units |
```

### Task 2.2: Create Event Hubs archive cheat-sheet.md

- [ ] Create `archive/az-204/02-event-hubs/cheat-sheet.md` with the Event Hubs portions from the original cheat-sheet:

```markdown
# Cheat Sheet -- Azure Event Hubs (Archived from AZ-204)

> **Archive notice:** This content was extracted from the AZ-204 event-based solutions module. Event Hubs is not part of the AI-200 exam scope.

## Event Grid vs Event Hubs -- Quick Comparison

| Feature | Event Grid | Event Hubs |
|---------|-----------|------------|
| **Purpose** | Event routing (reactive) | Event streaming (ingestion) |
| **Model** | Push (to handlers) | Pull (consumers read) |
| **Throughput** | 10M events/sec/topic | Millions/sec (per TU/PU/CU) |
| **Retention** | 24h (retry window) | 1-90 days (configurable) |
| **Ordering** | No guarantee | Per partition only |
| **Replay** | No | Yes (offset/timestamp) |
| **Protocols** | HTTP/HTTPS | AMQP, HTTPS, Kafka |
| **Message size** | 1 MB max (64 KB for EventGridEvent) | 1 MB (Standard), up to 20 MB (Dedicated) |
| **Pricing** | Per operation | Per TU/PU/CU + ingress |
| **Best for** | State change notifications | Telemetry, logs, streaming |

---

## Event Hubs Tier Comparison

| Feature | Basic | Standard | Premium | Dedicated |
|---------|-------|----------|---------|-----------|
| Scaling unit | N/A | TU | PU | CU |
| Ingress/unit | 1 MB/s | 1 MB/s | Elastic | ~100 TU |
| Egress/unit | 2 MB/s | 2 MB/s | Elastic | ~200 TU |
| Max units | N/A | 40 | 16 | 20 |
| Partitions/EH | 32 | 32 | 100 | 2000 |
| Consumer groups | 1 ($Default) | 20 | 100 | 100 |
| Max message | 256 KB | 1 MB | 1 MB (to 16 MB) | 1 MB (to 20 MB) |
| Retention | 1 day | 1-7 days | 1-90 days | 1-90 days |
| Capture | No | Yes | Yes | Yes |
| Schema Registry | No | Yes | Yes | Yes |
| Kafka support | No | Yes | Yes | Yes |
| Auto-inflate | No | Yes | Built-in | N/A |

---

## SDK Class Quick Reference

### Event Hubs (Azure.Messaging.EventHubs)

| Class | Package | Purpose |
|-------|---------|---------|
| `EventHubProducerClient` | EventHubs | Send events |
| `EventDataBatch` | EventHubs | Batch events for sending |
| `CreateBatchOptions` | EventHubs | Set PartitionKey or PartitionId |
| `EventData` | EventHubs | Single event with body + properties |
| `EventHubConsumerClient` | EventHubs | Read events (diagnostics/simple) |
| `EventProcessorClient` | EventHubs.Processor | Production processing + checkpointing |
| `ProcessEventArgs` | EventHubs.Processor | Event handler args (has `UpdateCheckpointAsync()`) |
| `ProcessErrorEventArgs` | EventHubs.Processor | Error handler args |
| `BlobContainerClient` | Storage.Blobs | Checkpoint store for EventProcessorClient |

### Key Methods

```
// Producer
producer.CreateBatchAsync(options?)  -->  EventDataBatch
batch.TryAdd(eventData)              -->  bool
producer.SendAsync(batch)            -->  void

// Consumer (simple)
consumer.ReadEventsAsync()                          -->  IAsyncEnumerable<PartitionEvent>
consumer.ReadEventsFromPartitionAsync(id, position) -->  IAsyncEnumerable<PartitionEvent>

// Processor
processor.ProcessEventAsync  += handler    // Register event handler
processor.ProcessErrorAsync  += handler    // Register error handler
processor.StartProcessingAsync()           // Begin processing
processor.StopProcessingAsync()            // Stop processing
args.UpdateCheckpointAsync()               // Checkpoint current position
```

---

## Event Hubs Capture

- Format: **Apache Avro** (binary + inline JSON schema)
- Destinations: Azure Blob Storage, Azure Data Lake Storage (Gen1 or Gen2)
- Time window: 60-900 seconds
- Size window: 10 MB - 500 MB
- Naming: `{Namespace}/{EventHub}/{PartitionId}/{Year}/{Month}/{Day}/{Hour}/{Minute}/{Second}`
- Empty files are created even with no events (configurable: skip empty archives)

---

## Common Exam Gotchas (Event Hubs)

1. **EventProcessorClient requires Blob Storage** -- not Table Storage, not Queue Storage, not Cosmos DB.
2. **Partitions cannot be changed after creation** on Standard tier.
3. **Cannot set both PartitionKey AND PartitionId** on `CreateBatchOptions`.
4. **`TryAdd()` returning false on an empty batch** means the single event exceeds the maximum message size.
5. **Checkpoint frequency is a trade-off:** Too frequent = overhead. Too infrequent = more reprocessing after failure.
6. **Consumer groups are independent views**, not filters. Every consumer group receives ALL events.
7. **Event Hubs for Kafka** requires Standard tier or above.
8. **Auto-inflate** only scales UP throughput units, never down.
```

### Task 2.3: Create Event Hubs archive practice-questions.md

- [ ] Create `archive/az-204/02-event-hubs/practice-questions.md` with the Event Hubs questions (Q5, Q6, Q7, Q8, Q11, Q13, Q15) from the original practice-questions.md:

```markdown
# Practice Questions -- Azure Event Hubs (Archived from AZ-204)

> **Archive notice:** These questions were extracted from the AZ-204 event-based solutions module. Event Hubs is not part of the AI-200 exam scope.

## Question 1

You are developing an event processing application using Azure Event Hubs. You need to ensure that all events from the same IoT device are processed in order. The event hub has 8 partitions. What should you do?

A. Use the device ID as the partition key when sending events
B. Send all events to partition 0
C. Create a separate consumer group for each device
D. Set the partition count to the number of devices

<details>
<summary>Answer</summary>

**A. Use the device ID as the partition key when sending events**

By using the device ID as the partition key, Event Hubs ensures that all events with the same partition key are sent to the same partition. Since events within a partition maintain their order, this guarantees ordering per device. Option B would work but creates a bottleneck (only one partition handles all events). Option C is incorrect because consumer groups provide independent views of the stream, not ordering guarantees. Option D is impractical and doesn't guarantee one device per partition since partition keys are hashed.
</details>

---

## Question 2

Which Azure Event Hubs SDK class should you use for production event processing that requires load balancing across multiple consumer instances and checkpoint management?

A. `EventHubConsumerClient`
B. `EventProcessorClient`
C. `EventHubProducerClient`
D. `PartitionReceiver`

<details>
<summary>Answer</summary>

**B. `EventProcessorClient`**

`EventProcessorClient` (from the `Azure.Messaging.EventHubs.Processor` package) is designed for production workloads. It provides automatic load balancing of partition ownership across multiple instances, checkpoint management using Azure Blob Storage, and fault tolerance. `EventHubConsumerClient` is a lower-level client suitable for diagnostics and simple scenarios but lacks load balancing and checkpoint management. `EventHubProducerClient` is for sending events. `PartitionReceiver` is a low-level class for reading from a single partition.
</details>

---

## Question 3

You configure Azure Event Hubs Capture on an event hub. In what format are captured events stored?

A. JSON
B. CSV
C. Apache Avro
D. Parquet

<details>
<summary>Answer</summary>

**C. Apache Avro**

Event Hubs Capture stores data in Apache Avro format. Avro is a compact binary serialization format that includes an inline JSON schema, making it self-describing and efficient for storage.
</details>

---

## Question 4

You are creating an EventProcessorClient for Azure Event Hubs. Which storage service is required for the checkpoint store?

A. Azure Queue Storage
B. Azure Table Storage
C. Azure Blob Storage
D. Azure Cosmos DB

<details>
<summary>Answer</summary>

**C. Azure Blob Storage**

`EventProcessorClient` requires an Azure Blob Storage container for storing checkpoints and managing partition ownership. The constructor takes a `BlobContainerClient` as its first parameter.
</details>

---

## Question 5

Your Azure Event Hubs namespace uses the Standard tier with 4 throughput units. What is the maximum ingress rate?

A. 1 MB/s
B. 4 MB/s
C. 8 MB/s
D. 16 MB/s

<details>
<summary>Answer</summary>

**B. 4 MB/s**

In the Standard tier, each throughput unit provides 1 MB/s of ingress and 2 MB/s of egress. With 4 throughput units, the maximum ingress is 4 x 1 MB/s = 4 MB/s.
</details>

---

## Question 6

You are developing an application that sends events to Azure Event Hubs using the .NET SDK. You create an `EventDataBatch` and call `TryAdd()` to add an event, but it returns `false` on an empty batch. What is the most likely cause?

A. The event hub has reached its maximum partition count
B. The single event exceeds the maximum allowed message size
C. The producer client connection has timed out
D. The consumer group quota has been reached

<details>
<summary>Answer</summary>

**B. The single event exceeds the maximum allowed message size**

`TryAdd()` returns `false` when adding the event would cause the batch to exceed its maximum size. If `TryAdd()` returns `false` on an empty batch, it means the single event is larger than the maximum batch size (typically 1 MB for Standard tier).
</details>

---

## Question 7

You are designing an event-driven architecture. You need a service that can ingest 2 million events per second from IoT devices, retain events for 7 days, and replay events from any point in the retention period. The data will be processed by multiple independent consumer applications. Which Azure service should you use?

A. Azure Event Grid
B. Azure Event Hubs
C. Azure Service Bus Queue
D. Azure Queue Storage

<details>
<summary>Answer</summary>

**B. Azure Event Hubs**

Azure Event Hubs is designed for high-throughput event ingestion (millions of events per second), supports configurable retention periods, and allows event replay by reading from any offset or timestamp. Multiple independent consumers can read the same stream using different consumer groups.
</details>
```

### Task 2.4: Create Event Hubs archive hands-on-lab.md

- [ ] Create `archive/az-204/02-event-hubs/hands-on-lab.md` with Labs 2 and 3 (the Event Hubs labs) from the original hands-on-lab.md:

```markdown
# Hands-On Labs -- Azure Event Hubs (Archived from AZ-204)

> **Archive notice:** These labs were extracted from the AZ-204 event-based solutions module. Event Hubs is not part of the AI-200 exam scope.

## Prerequisites

- Azure subscription
- Azure CLI installed (`az --version`)
- .NET 8 SDK installed (`dotnet --version`)
- Visual Studio Code or Visual Studio

---

## Lab 1: Create Event Hub, Send and Receive Events with .NET SDK

### Objective

Create an Event Hubs namespace and event hub, then send and receive events using the .NET SDK with EventProcessorClient.

### Step 1: Set Up Variables

```bash
RESOURCE_GROUP="rg-eventhubs-lab"
LOCATION="eastus"
EH_NAMESPACE="ehns-lab-$RANDOM"
EH_NAME="eh-orders"
STORAGE_NAME="stehcheckpoint$RANDOM"
CONTAINER_NAME="checkpoints"

az group create --name $RESOURCE_GROUP --location $LOCATION
```

### Step 2: Create Event Hubs Namespace and Event Hub

```bash
az eventhubs namespace create \
  --name $EH_NAMESPACE \
  --resource-group $RESOURCE_GROUP \
  --location $LOCATION \
  --sku Standard \
  --capacity 1

az eventhubs eventhub create \
  --name $EH_NAME \
  --namespace-name $EH_NAMESPACE \
  --resource-group $RESOURCE_GROUP \
  --partition-count 4 \
  --message-retention 1

az eventhubs eventhub consumer-group create \
  --name "order-processor" \
  --eventhub-name $EH_NAME \
  --namespace-name $EH_NAMESPACE \
  --resource-group $RESOURCE_GROUP

EH_CONNECTION=$(az eventhubs namespace authorization-rule keys list \
  --name RootManageSharedAccessKey \
  --namespace-name $EH_NAMESPACE \
  --resource-group $RESOURCE_GROUP \
  --query "primaryConnectionString" --output tsv)

echo "Connection String: $EH_CONNECTION"
```

### Step 3: Create Storage Account for Checkpointing

```bash
az storage account create \
  --name $STORAGE_NAME \
  --resource-group $RESOURCE_GROUP \
  --location $LOCATION \
  --sku Standard_LRS

az storage container create \
  --name $CONTAINER_NAME \
  --account-name $STORAGE_NAME

STORAGE_CONNECTION=$(az storage account show-connection-string \
  --name $STORAGE_NAME \
  --resource-group $RESOURCE_GROUP \
  --query "connectionString" --output tsv)
```

### Step 4: Create the .NET Console Application

```bash
mkdir EventHubsLab && cd EventHubsLab
dotnet new console --name EventHubsLab
cd EventHubsLab

dotnet add package Azure.Messaging.EventHubs
dotnet add package Azure.Messaging.EventHubs.Processor
dotnet add package Azure.Storage.Blobs
```

(See code in the original AZ-204 event-based solutions hands-on-lab for the full Program.cs)

### Cleanup

```bash
az group delete --name $RESOURCE_GROUP --yes --no-wait
```

---

## Lab 2: Implement Event Hubs Capture to Blob Storage

### Objective

Enable Event Hubs Capture to automatically archive events to Azure Blob Storage in Avro format.

(See the original AZ-204 event-based solutions hands-on-lab for the full lab steps)

### Cleanup

```bash
az group delete --name $RESOURCE_GROUP --yes --no-wait
```
```

### Task 2.5: Create Event Hubs archive README.md

- [ ] Create `archive/az-204/02-event-hubs/README.md`:

```markdown
# Azure Event Hubs (Archived from AZ-204)

> **Archive notice:** Event Hubs is not part of the AI-200 exam scope. This content is preserved from the AZ-204 study guide for reference.

## Overview

Azure Event Hubs is a big-data streaming platform and event ingestion service, capable of receiving and processing millions of events per second. It was covered under the AZ-204 exam domain "Connect to and Consume Azure Services."

## Study Materials

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes |
| [cheat-sheet.md](cheat-sheet.md) | Quick reference |
| [practice-questions.md](practice-questions.md) | Practice exam questions |
| [hands-on-lab.md](hands-on-lab.md) | Lab exercises |
```

### Task 2.6: Move Event Hubs code example to archive

- [ ] Run:
```bash
cd /Users/martino/Work/github/azure-developer-associate
mkdir -p archive/az-204/02-event-hubs/code-examples
git mv 05-connect-consume-services/02-event-based-solutions/code-examples/event-hubs.cs archive/az-204/02-event-hubs/code-examples/event-hubs.cs
```

---

## Block 3: Split Authentication-Authorization (Graph+SAS to Archive, Managed Identity to Key Vault notes)

The file `03-azure-security/01-authentication-authorization/` contains: Microsoft Identity Platform + MSAL (sections 1-5, 8), SAS (section 6), Microsoft Graph (section 7). For AI-200:
- Managed identity content is already well-covered in `02-secure-solutions/notes.md` section 3. No extraction needed from auth module.
- Graph + SAS content goes to archive.
- MSAL/Identity Platform content goes to archive (not in AI-200 scope).
- The entire auth directory is archived since none of its primary topics are in AI-200.

### Task 3.1: Move entire authentication-authorization to archive as graph-and-sas

Since all content in this directory (MSAL, Graph, SAS, identity platform) is out of AI-200 scope, archive the whole directory. We name it `03-graph-and-sas` per the target structure.

- [ ] Run:
```bash
cd /Users/martino/Work/github/azure-developer-associate
git mv 03-azure-security/01-authentication-authorization/README.md archive/az-204/03-graph-and-sas/README.md
git mv 03-azure-security/01-authentication-authorization/notes.md archive/az-204/03-graph-and-sas/notes.md
git mv 03-azure-security/01-authentication-authorization/cheat-sheet.md archive/az-204/03-graph-and-sas/cheat-sheet.md
git mv 03-azure-security/01-authentication-authorization/practice-questions.md archive/az-204/03-graph-and-sas/practice-questions.md
git mv 03-azure-security/01-authentication-authorization/hands-on-lab.md archive/az-204/03-graph-and-sas/hands-on-lab.md
git mv 03-azure-security/01-authentication-authorization/code-examples archive/az-204/03-graph-and-sas/code-examples
```

### Task 3.2: Add archive notice to graph-and-sas README

- [ ] Prepend an archive notice to `archive/az-204/03-graph-and-sas/README.md`. Replace the first line with:

```markdown
# Authentication, Graph, and SAS (Archived from AZ-204)

> **Archive notice:** Microsoft Identity Platform, MSAL, Microsoft Graph, and Shared Access Signatures are not part of the AI-200 exam scope. Managed identity content is covered in the AI-200 study guide under [Secrets and Configuration](../../06-secrets-and-configuration/). This content is preserved for AZ-204 reference.

## Original AZ-204 Domain

Domain 3: Implement Azure Security (15-20%)
```

The rest of the file can remain as-is since it's an archive.

---

## Block 4: Split Secure-Solutions (Key Vault vs App Config)

The file `03-azure-security/02-secure-solutions/` contains Key Vault (sections 1-2), Managed Identities (section 3), App Configuration (section 4), and comparison (section 5). For AI-200:
- Key Vault + Managed Identities -> `06-secrets-and-configuration/01-key-vault/`
- App Configuration -> `06-secrets-and-configuration/02-app-configuration/`

Since the files are well-structured with clear section boundaries, we will move the entire directory first to key-vault, then create app-configuration files by extracting content.

### Task 4.1: Create destination directories

- [ ] Run:
```bash
cd /Users/martino/Work/github/azure-developer-associate
mkdir -p 06-secrets-and-configuration/01-key-vault/code-examples
mkdir -p 06-secrets-and-configuration/02-app-configuration/code-examples
```

### Task 4.2: Move secure-solutions files to key-vault as base

- [ ] Run:
```bash
cd /Users/martino/Work/github/azure-developer-associate
git mv 03-azure-security/02-secure-solutions/notes.md 06-secrets-and-configuration/01-key-vault/notes.md
git mv 03-azure-security/02-secure-solutions/cheat-sheet.md 06-secrets-and-configuration/01-key-vault/cheat-sheet.md
git mv 03-azure-security/02-secure-solutions/practice-questions.md 06-secrets-and-configuration/01-key-vault/practice-questions.md
git mv 03-azure-security/02-secure-solutions/hands-on-lab.md 06-secrets-and-configuration/01-key-vault/hands-on-lab.md
git mv 03-azure-security/02-secure-solutions/code-examples/keyvault-operations.cs 06-secrets-and-configuration/01-key-vault/code-examples/keyvault-operations.cs
git mv 03-azure-security/02-secure-solutions/code-examples/managed-identity.cs 06-secrets-and-configuration/01-key-vault/code-examples/managed-identity.cs
git mv 03-azure-security/02-secure-solutions/code-examples/app-configuration.cs 06-secrets-and-configuration/02-app-configuration/code-examples/app-configuration.cs
```

### Task 4.3: Create key-vault README

- [ ] Create `06-secrets-and-configuration/01-key-vault/README.md`:

```markdown
# Azure Key Vault and Managed Identities

## Learning Path 6: Secrets and Configuration

### Overview

This module covers Azure Key Vault for secret, key, and certificate management, and Managed Identities for credential-free authentication to Azure services. These are foundational skills for the AI-200 exam -- every AI application needs secure access to model endpoints, connection strings, and API keys.

### AI-200 Relevance

Key Vault and managed identities appear across multiple AI-200 learning paths:
- Storing Azure OpenAI API keys and connection strings
- Authenticating to Cosmos DB, Redis, and PostgreSQL from application code
- Key Vault references in App Service and Container Apps
- Workload identity for AKS pods accessing Azure services

### Learning Objectives

After completing this module, you should be able to:

1. Create and configure Azure Key Vault instances with RBAC authorization
2. Store and retrieve secrets, keys, and certificates using the .NET SDK
3. Implement system-assigned and user-assigned managed identities
4. Use `DefaultAzureCredential` for environment-agnostic authentication
5. Configure Key Vault references in App Service settings
6. Apply least-privilege access patterns for Key Vault

### Study Materials

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Key Vault, managed identities, and authentication patterns |
| [code-examples/keyvault-operations.cs](code-examples/keyvault-operations.cs) | Key Vault SDK operations in C# |
| [code-examples/managed-identity.cs](code-examples/managed-identity.cs) | Managed identity usage patterns |
| [practice-questions.md](practice-questions.md) | Practice questions |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step lab exercises |
| [cheat-sheet.md](cheat-sheet.md) | Quick reference |

### Microsoft Learn

- [Implement Azure Key Vault](https://learn.microsoft.com/en-us/training/modules/implement-azure-key-vault/)
- [Implement managed identities](https://learn.microsoft.com/en-us/training/modules/implement-managed-identities/)
```

### Task 4.4: Create app-configuration README

- [ ] Create `06-secrets-and-configuration/02-app-configuration/README.md`:

```markdown
# Azure App Configuration

## Learning Path 6: Secrets and Configuration

### Overview

Azure App Configuration is a managed service for centralizing application settings and feature flags. It complements Key Vault (for secrets) by providing dynamic configuration management, label-based environments, and feature flag capabilities.

### AI-200 Relevance

App Configuration is used to manage:
- Feature flags for AI feature rollouts (e.g., enabling a new model version for a percentage of users)
- Centralized settings for AI endpoints, model versions, and prompt templates
- Environment-specific configurations across dev/staging/production
- Key Vault references for secrets alongside non-secret configuration

### Learning Objectives

After completing this module, you should be able to:

1. Create and configure Azure App Configuration stores
2. Manage key-value pairs with labels for environment separation
3. Implement feature flags with targeting and time-window filters
4. Configure dynamic refresh using sentinel keys
5. Integrate Key Vault references in App Configuration

### Study Materials

| File | Description |
|------|-------------|
| [notes.md](notes.md) | App Configuration concepts, feature flags, and refresh patterns |
| [code-examples/app-configuration.cs](code-examples/app-configuration.cs) | App Configuration SDK patterns |
| [practice-questions.md](practice-questions.md) | Practice questions |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step lab exercises |
| [cheat-sheet.md](cheat-sheet.md) | Quick reference |

### Microsoft Learn

- [Implement Azure App Configuration](https://learn.microsoft.com/en-us/training/modules/implement-azure-app-configuration/)
```

### Task 4.5: Create App Configuration notes.md (extracted from secure-solutions)

- [ ] Create `06-secrets-and-configuration/02-app-configuration/notes.md` with sections 4 and 5 from the original secure-solutions notes:

```markdown
# Azure App Configuration -- Study Notes

## 1. Overview

Azure App Configuration is a managed service for centralizing application settings and feature flags. It complements Azure Key Vault (which stores secrets) and App Service settings (which are per-app).

**Key benefits:**
- Centralized configuration management
- Dynamic configuration updates without redeployment
- Feature flag management
- Integration with Key Vault for secret references
- Label-based configuration for multiple environments

## 2. Key-Value Pairs

- Fundamental data model: **key-value pairs**
- Keys are case-sensitive and can use any Unicode character
- Keys are commonly organized with a delimiter: `AppName:Service:Setting` or `AppName/Service/Setting`
- Values are Unicode strings
- Each key-value pair has an **optional label** for versioning/environment separation

## 3. Labels

Labels are used to create variants of a key-value pair:

| Key | Label | Value |
|-----|-------|-------|
| ConnectionString | Development | `Server=dev-sql;...` |
| ConnectionString | Staging | `Server=staging-sql;...` |
| ConnectionString | Production | `Server=prod-sql;...` |
| ConnectionString | *(null/empty)* | `Server=default-sql;...` |

- Labels are optional; the default label is `null` (displayed as `(No label)`)
- Use labels to differentiate environments, regions, or versions
- Query by label: `az appconfig kv list --label Production`

## 4. Feature Flags

Feature flags (feature management) allow you to toggle features without redeploying code.

**Components:**
- **Feature flag** -- a key-value pair with a specific schema (prefixed with `.appconfig.featureflag/`)
- **Feature manager** -- application library that handles feature flag lifecycle
- **Feature filter** -- a rule for evaluating whether a feature is on or off

**Built-in filters:**
| Filter | Description |
|--------|-------------|
| **AlwaysOn** | Always enabled |
| **TimeWindow** | Active during a specified time window |
| **Targeting** | Enabled for specific users, groups, or a percentage |
| **Custom** | Your own filter logic |

**Usage in .NET:**
```csharp
// In Program.cs
builder.Configuration.AddAzureAppConfiguration(options =>
{
    options.Connect(connectionString)
           .UseFeatureFlags();
});

builder.Services.AddFeatureManagement();
```

```csharp
// In a controller or service
if (await _featureManager.IsEnabledAsync("Beta"))
{
    // Show beta feature
}
```

## 5. Configuration Refresh and Sentinel Keys

App Configuration supports dynamic refresh -- updating configuration values without restarting the application.

**How it works:**
1. Register a **sentinel key** (a key whose change signals that all configuration should be refreshed)
2. Set a **cache expiration** interval (how often to check for changes)
3. When the sentinel key changes, all registered configuration values are refreshed

**Why a sentinel key?**
- Without it, every key would need to be checked individually (many HTTP requests)
- With a sentinel key, only one key is polled; when it changes, everything refreshes
- This is an **atomic update** pattern -- change all values, then update the sentinel last

```csharp
builder.Configuration.AddAzureAppConfiguration(options =>
{
    options.Connect(connectionString)
           .ConfigureRefresh(refresh =>
           {
               refresh.Register("Settings:Sentinel", refreshAll: true)
                      .SetCacheExpiration(TimeSpan.FromSeconds(30));
           });
});
```

> **Exam Tip:** The sentinel key pattern is a common exam topic. Remember: change all your config values first, then update the sentinel key last. The `refreshAll: true` parameter means all values are refreshed when the sentinel changes.

## 6. Key Vault References in App Configuration

App Configuration can store references to Key Vault secrets instead of the secret values themselves:

- The key-value content type is set to `application/vnd.microsoft.appconfig.keyvaultref+json;charset=utf-8`
- The value contains the Key Vault secret URI
- When the application reads the configuration, the App Configuration SDK automatically resolves the Key Vault reference using the provided credential

```csharp
builder.Configuration.AddAzureAppConfiguration(options =>
{
    options.Connect(connectionString)
           .ConfigureKeyVault(kv =>
           {
               kv.SetCredential(new DefaultAzureCredential());
           });
});
```

> **Exam Tip:** Key Vault references in App Configuration require the application to have access to BOTH App Configuration AND Key Vault. The SDK handles resolving the reference automatically.

## 7. App Configuration vs App Service Settings vs Key Vault

| Feature | App Service Settings | App Configuration | Key Vault |
|---------|---------------------|-------------------|-----------|
| **Purpose** | Per-app settings | Centralized config | Secret storage |
| **Scope** | Single App Service | Multiple apps/services | Multiple apps/services |
| **Dynamic refresh** | Requires restart | Yes (with sentinel) | N/A (versioned) |
| **Feature flags** | No | Yes | No |
| **Labels/environments** | Slot settings | Yes (labels) | No (separate vaults) |
| **Encryption** | Encrypted at rest | Encrypted at rest | HSM-backed (Premium) |
| **Store secrets?** | Yes (less secure) | No (use KV references) | Yes (recommended) |
| **Access control** | App Service access | Azure RBAC | RBAC or access policies |

**Decision guide:**
- **Use Key Vault for:** Secrets, keys, certificates, connection strings with passwords, API keys, encryption keys
- **Use App Configuration for:** Non-secret configuration, feature flags, shared settings across services, labeled environment configs
- **Use App Service settings for:** Simple per-app settings, settings that override appsettings.json, slot-specific settings
- **Use App Configuration + Key Vault references for:** Centralized config where some values are secrets

## 8. CLI Commands

```bash
# App Configuration
az appconfig create --name <config> --resource-group <rg> --location <loc>
az appconfig kv set --name <config> --key <key> --value <value>
az appconfig kv set --name <config> --key <key> --value <value> --label <label>
az appconfig feature set --name <config> --feature <flag>
az appconfig feature enable --name <config> --feature <flag>
```
```

### Task 4.6: Create App Configuration cheat-sheet.md (extracted)

- [ ] Create `06-secrets-and-configuration/02-app-configuration/cheat-sheet.md`:

```markdown
# Cheat Sheet - Azure App Configuration

## Key Naming Conventions

- Keys are **case-sensitive**
- Use delimiters: `AppName:Service:Setting` or `AppName/Service/Setting`
- Feature flags are prefixed: `.appconfig.featureflag/FeatureName`
- Labels differentiate environments: `Development`, `Staging`, `Production`
- Null label = default/fallback value

## Refresh Pattern

```
1. .Select(KeyFilter.Any, LabelFilter.Null)     -- load defaults
2. .Select(KeyFilter.Any, "Production")          -- override with env-specific
3. .ConfigureRefresh(r => r.Register("Sentinel", refreshAll: true))
4. app.UseAzureAppConfiguration();               -- middleware for refresh
```

**Sentinel key pattern:** Update all config values first, then update sentinel key LAST.

---

## Key Vault Reference Formats

### In App Service Settings
```
@Microsoft.KeyVault(SecretUri=https://vault.vault.azure.net/secrets/name/)
@Microsoft.KeyVault(VaultName=vault;SecretName=name;SecretVersion=abc)
```

### In App Configuration
- Content type: `application/vnd.microsoft.appconfig.keyvaultref+json;charset=utf-8`
- CLI: `az appconfig kv set-keyvault --key "MyKey" --secret-identifier "https://..."`
- Requires credential in `.ConfigureKeyVault(kv => kv.SetCredential(...))`

---

## Feature Flag Filters

| Filter | Description |
|--------|-------------|
| **AlwaysOn** | Always enabled |
| **TimeWindow** | Active during a specified time window |
| **Targeting** | Enabled for specific users, groups, or a percentage |
| **Custom** | Your own filter logic |

---

## SDK Pattern

```csharp
builder.Configuration.AddAzureAppConfiguration(options =>
{
    options.Connect(connectionString)        // or Connect(new Uri(...), credential)
           .Select(KeyFilter.Any, label)
           .ConfigureRefresh(...)
           .ConfigureKeyVault(...)
           .UseFeatureFlags();
});

builder.Services.AddFeatureManagement();
await _featureManager.IsEnabledAsync("FeatureName");
```

---

## Exam Gotchas

1. **Labels are case-sensitive.** `Production` and `production` are different labels.
2. **Later `.Select()` calls override earlier ones** for matching keys. Load defaults first, then environment-specific.
3. **`IOptionsSnapshot<T>`** (scoped) reflects dynamic changes. **`IOptions<T>`** (singleton) does NOT.
4. **`UseAzureAppConfiguration()` middleware** is required for dynamic refresh to work.
5. **Sentinel key `refreshAll: true`** refreshes ALL values when sentinel changes.
6. **App Configuration Key Vault references** require access to BOTH App Configuration AND Key Vault.
7. **Double dashes in Key Vault secret names** (`ConnectionStrings--Database`) map to colons (`ConnectionStrings:Database`).

---

## Quick CLI Reference

```bash
az appconfig create --name <cfg> --resource-group <rg> --location <loc>
az appconfig kv set --name <cfg> --key <k> --value <v> [--label <l>]
az appconfig kv set-keyvault --name <cfg> --key <k> --secret-identifier <uri>
az appconfig feature set --name <cfg> --feature <f>
az appconfig feature enable --name <cfg> --feature <f>
```
```

### Task 4.7: Create App Configuration practice-questions.md (extracted)

- [ ] Create `06-secrets-and-configuration/02-app-configuration/practice-questions.md` with questions 9, 10, 11, and 15 from the original secure-solutions practice-questions (these are the App Configuration questions):

```markdown
# Practice Questions - Azure App Configuration

## Question 1

You are implementing dynamic configuration refresh in an ASP.NET Core application using Azure App Configuration. You want to update multiple configuration values atomically. Which approach should you use?

A. Update each key individually; the application will detect changes on the next request
B. Use a sentinel key -- update all values first, then update the sentinel key to trigger a refresh of all values
C. Restart the application after making configuration changes
D. Use Azure Event Grid to push configuration changes to the application

<details>
<summary>Answer</summary>

**B. Use a sentinel key -- update all values first, then update the sentinel key to trigger a refresh of all values**

The sentinel key pattern ensures atomic configuration updates. The application only polls the sentinel key. When it detects a change with `refreshAll: true`, it reloads all configuration values at once.
</details>

---

## Question 2

You are configuring Azure App Configuration to load environment-specific settings. You have:

| Key | Label | Value |
|-----|-------|-------|
| App:Color | (null) | white |
| App:Color | Production | blue |
| App:Size | (null) | 14 |

Your code uses:
```csharp
options.Select(KeyFilter.Any, LabelFilter.Null)
       .Select(KeyFilter.Any, "Production");
```

What value will `Configuration["App:Color"]` return?

A. white
B. blue
C. null
D. An error occurs

<details>
<summary>Answer</summary>

**B. blue**

Later `.Select()` calls override earlier ones for matching keys. The first `.Select()` loads `App:Color = white` (null label). The second `.Select()` loads `App:Color = blue` (Production label), which overrides the previous value.
</details>

---

## Question 3

You are configuring Key Vault references in Azure App Configuration. What does the application need access to?

A. Only Azure App Configuration
B. Only Azure Key Vault
C. Both Azure App Configuration and Azure Key Vault
D. Azure App Configuration, Key Vault, and Azure Active Directory

<details>
<summary>Answer</summary>

**C. Both Azure App Configuration and Azure Key Vault**

The application must have read access to App Configuration (to read the reference) AND read access to Key Vault (to resolve the secret value).
</details>

---

## Question 4

You are implementing feature flags using Azure App Configuration. You want a feature enabled only for users in the "BetaTesters" group with a 50% rollout. Which feature filter should you use?

A. TimeWindowFilter
B. TargetingFilter
C. PercentageFilter
D. AlwaysOnFilter

<details>
<summary>Answer</summary>

**B. TargetingFilter**

The Targeting filter allows enabling features for specific users, groups (with rollout percentages), and a default rollout percentage.
</details>
```

### Task 4.8: Create App Configuration hands-on-lab.md (extracted)

- [ ] Create `06-secrets-and-configuration/02-app-configuration/hands-on-lab.md` with Lab 3 from the original secure-solutions hands-on-lab:

```markdown
# Hands-On Lab - Azure App Configuration

## Prerequisites

- Azure subscription (free tier works)
- Azure CLI installed (`az --version`)
- .NET 8 SDK installed (`dotnet --version`)
- Visual Studio Code or Visual Studio

## Lab: Set Up Azure App Configuration with Feature Flags

### Objective

Create an Azure App Configuration store, configure key-value pairs with labels, set up feature flags, and implement dynamic configuration refresh with a sentinel key.

### Step 1: Create Azure Resources

```bash
RESOURCE_GROUP="rg-ai200-appconfig-lab"
LOCATION="eastus"
APPCONFIG_NAME="appconfig-lab-$(openssl rand -hex 4)"

az group create --name $RESOURCE_GROUP --location $LOCATION

az appconfig create \
    --name $APPCONFIG_NAME \
    --resource-group $RESOURCE_GROUP \
    --location $LOCATION \
    --sku Standard

# Add key-value pairs with labels
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Title" --value "My App (Default)" --yes
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Title" --value "My App (Dev)" --label Development --yes
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Title" --value "My App (Prod)" --label Production --yes

az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Color" --value "white" --yes
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Color" --value "green" --label Development --yes
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Color" --value "blue" --label Production --yes

az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:FontSize" --value "14" --yes

# Set up sentinel key
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Sentinel" --value "1" --yes

# Create feature flags
az appconfig feature set --name $APPCONFIG_NAME --feature Beta --yes
az appconfig feature enable --name $APPCONFIG_NAME --feature Beta --yes
az appconfig feature set --name $APPCONFIG_NAME --feature DarkMode --yes

APPCONFIG_CONN=$(az appconfig credential list \
    --name $APPCONFIG_NAME \
    --resource-group $RESOURCE_GROUP \
    --query "[?name=='Primary Read Only'].connectionString" -o tsv)

echo "Connection String: $APPCONFIG_CONN"
```

### Step 2: Create ASP.NET Core Web Application

```bash
mkdir appconfig-lab && cd appconfig-lab
dotnet new mvc
dotnet add package Microsoft.Azure.AppConfiguration.AspNetCore
dotnet add package Microsoft.FeatureManagement.AspNetCore
```

(See the AI-200 study guide for updated code examples in later chunks.)

### Step 3: Test Dynamic Refresh

```bash
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Color" --value "yellow" --yes
az appconfig kv set --name $APPCONFIG_NAME --key "App:Settings:Sentinel" --value "2" --yes
# Wait 10 seconds, then refresh the browser
```

### Cleanup

```bash
az group delete --name $RESOURCE_GROUP --yes --no-wait
```
```

---

## Block 5: Create New Learning Path Directory Structure with Section READMEs

### Task 5.1: Create all new directories

- [ ] Run:
```bash
cd /Users/martino/Work/github/azure-developer-associate
mkdir -p 01-container-hosting/01-container-registry/code-examples
mkdir -p 01-container-hosting/02-app-service-containers/code-examples
mkdir -p 01-container-hosting/03-container-apps/code-examples
mkdir -p 01-container-hosting/04-aks-deployment
mkdir -p 01-container-hosting/05-aks-configuration
mkdir -p 01-container-hosting/06-aks-monitoring
mkdir -p 02-cosmos-db/01-cosmos-nosql-ai
mkdir -p 03-postgresql-vector-search/01-postgresql-fundamentals
mkdir -p 03-postgresql-vector-search/02-pgvector-embeddings
mkdir -p 03-postgresql-vector-search/03-vector-search-optimization
mkdir -p 04-azure-managed-redis/01-redis-data-operations
mkdir -p 04-azure-managed-redis/02-redis-event-messaging
mkdir -p 04-azure-managed-redis/03-redis-vector-storage
mkdir -p 05-backend-services/01-service-bus/code-examples
mkdir -p 05-backend-services/02-event-grid/code-examples
mkdir -p 05-backend-services/03-azure-functions/code-examples
mkdir -p 06-secrets-and-configuration
mkdir -p 07-observability/01-opentelemetry
mkdir -p 07-observability/02-logs-metrics-analysis
mkdir -p docs
```

### Task 5.2: Create 01-container-hosting README

- [ ] Create `01-container-hosting/README.md`:

```markdown
# Learning Path 1: Container Hosting

Build, deploy, and operate containerized AI applications on Azure using ACR, App Service, Container Apps, and AKS.

## Topics

| # | Topic | Status | Description |
|---|-------|--------|-------------|
| 01 | [Container Registry](01-container-registry/) | Migrated | ACR tiers, ACR Tasks, image management |
| 02 | [App Service Containers](02-app-service-containers/) | Migrated | Container deployment to App Service |
| 03 | [Container Apps](03-container-apps/) | Migrated | Serverless containers, KEDA scaling, Dapr |
| 04 | [AKS Deployment](04-aks-deployment/) | Placeholder | Cluster creation, workload deployment |
| 05 | [AKS Configuration](05-aks-configuration/) | Placeholder | Networking, identity, storage |
| 06 | [AKS Monitoring](06-aks-monitoring/) | Placeholder | Container Insights, Prometheus, Grafana |

## AI-200 Exam Relevance

Container hosting is central to the AI-200 exam. AKS is new relative to AZ-204, reflecting the shift toward production-grade container orchestration for AI workloads. Container Apps remains important for event-driven and serverless AI scenarios.

## Study Order

1. Start with Container Registry (foundation for all container work)
2. Choose your deployment target: App Service Containers (simplest), Container Apps (serverless), or AKS (full control)
3. For AKS, work through deployment, configuration, and monitoring in order
```

### Task 5.3: Create 02-cosmos-db README

- [ ] Create `02-cosmos-db/README.md`:

```markdown
# Learning Path 2: Cosmos DB

Design and implement Cosmos DB NoSQL solutions for AI applications, including vector search capabilities.

## Topics

| # | Topic | Status | Description |
|---|-------|--------|-------------|
| 01 | [Cosmos DB NoSQL for AI](01-cosmos-nosql-ai/) | Placeholder | SDK, consistency, change feed, vector search |

## AI-200 Exam Relevance

Cosmos DB remains in the AI-200 exam but with an expanded focus on vector search and AI integration patterns. The NoSQL API is the primary focus, with emphasis on using Cosmos DB as a vector store alongside traditional document operations.

## What Changed from AZ-204

- Cosmos DB fundamentals (consistency levels, SDK, partitioning) carry over
- New: vector search capabilities, embedding storage patterns
- New: integration with Azure OpenAI for RAG architectures
```

### Task 5.4: Create 03-postgresql-vector-search README

- [ ] Create `03-postgresql-vector-search/README.md`:

```markdown
# Learning Path 3: PostgreSQL Vector Search

Implement vector search and embedding storage using Azure Database for PostgreSQL Flexible Server with pgvector.

## Topics

| # | Topic | Status | Description |
|---|-------|--------|-------------|
| 01 | [PostgreSQL Fundamentals](01-postgresql-fundamentals/) | Placeholder | Flexible Server, configuration, connectivity |
| 02 | [pgvector Embeddings](02-pgvector-embeddings/) | Placeholder | Extension setup, embedding storage, indexing |
| 03 | [Vector Search Optimization](03-vector-search-optimization/) | Placeholder | HNSW/IVFFlat indexes, query tuning, hybrid search |

## AI-200 Exam Relevance

PostgreSQL with pgvector is entirely new to AI-200 (not in AZ-204). It represents the AI-200 philosophy that developers need to understand vector databases as a core building block for AI applications, specifically for RAG (Retrieval-Augmented Generation) patterns.

## Prerequisites

- Basic SQL knowledge
- Understanding of embeddings and vector similarity concepts (covered in Azure OpenAI learning paths)
```

### Task 5.5: Create 04-azure-managed-redis README

- [ ] Create `04-azure-managed-redis/README.md`:

```markdown
# Learning Path 4: Azure Managed Redis

Implement caching, real-time messaging, and vector storage using Azure Managed Redis.

## Topics

| # | Topic | Status | Description |
|---|-------|--------|-------------|
| 01 | [Redis Data Operations](01-redis-data-operations/) | Placeholder | Connection, data types, caching patterns |
| 02 | [Redis Event Messaging](02-redis-event-messaging/) | Placeholder | Pub/Sub, Streams, real-time patterns |
| 03 | [Redis Vector Storage](03-redis-vector-storage/) | Placeholder | RediSearch, vector similarity, hybrid queries |

## AI-200 Exam Relevance

Azure Managed Redis is entirely new to AI-200 (replacing Azure Cache for Redis from AZ-204). The scope is broader: beyond caching, AI-200 tests Redis as a vector store and real-time messaging layer for AI applications.

## What Changed from AZ-204

- AZ-204 covered Azure Cache for Redis basics (caching patterns, connection)
- AI-200 expands to Azure Managed Redis with vector search, pub/sub messaging, and Streams
- Redis as a vector store for low-latency similarity search is a new AI-200 topic
```

### Task 5.6: Create 05-backend-services README

- [ ] Create `05-backend-services/README.md`:

```markdown
# Learning Path 5: Backend Services

Implement messaging, event routing, and serverless compute for AI application backends.

## Topics

| # | Topic | Status | Description |
|---|-------|--------|-------------|
| 01 | [Service Bus](01-service-bus/) | Migrated | Queues, topics, sessions, dead-lettering |
| 02 | [Event Grid](02-event-grid/) | Migrated | Event routing, subscriptions, filtering |
| 03 | [Azure Functions](03-azure-functions/) | Migrated | Triggers, bindings, durable functions |

## AI-200 Exam Relevance

These three services carry forward from AZ-204 with minimal changes. Service Bus handles reliable messaging for AI workflows, Event Grid routes events between services, and Azure Functions provides serverless compute for event-driven AI processing.

## Study Order

1. Azure Functions (most broadly applicable)
2. Service Bus (messaging patterns)
3. Event Grid (event routing)
```

### Task 5.7: Create 06-secrets-and-configuration README

- [ ] Create `06-secrets-and-configuration/README.md`:

```markdown
# Learning Path 6: Secrets and Configuration

Manage secrets, configuration, and feature flags for AI applications using Key Vault and App Configuration.

## Topics

| # | Topic | Status | Description |
|---|-------|--------|-------------|
| 01 | [Key Vault](01-key-vault/) | Migrated | Secrets, keys, certificates, managed identities |
| 02 | [App Configuration](02-app-configuration/) | Migrated | Key-value config, feature flags, sentinel keys |

## AI-200 Exam Relevance

Secret management and configuration are foundational for AI applications. Every Azure OpenAI deployment needs API keys stored in Key Vault. Feature flags enable gradual AI model rollouts. Managed identities provide credential-free access to all Azure AI services.

## What Changed from AZ-204

- Key Vault and App Configuration content carries over largely unchanged
- Managed identities remain critical and are expanded for AKS workload identity scenarios
- SAS tokens and Microsoft Graph are no longer tested (archived)
```

### Task 5.8: Create 07-observability README

- [ ] Create `07-observability/README.md`:

```markdown
# Learning Path 7: Observability

Monitor, troubleshoot, and optimize AI applications using OpenTelemetry and Azure Monitor.

## Topics

| # | Topic | Status | Description |
|---|-------|--------|-------------|
| 01 | [OpenTelemetry](01-opentelemetry/) | Placeholder | OTel SDK, traces, metrics, exporters |
| 02 | [Logs, Metrics, and Analysis](02-logs-metrics-analysis/) | Placeholder | Azure Monitor, KQL, dashboards, alerts |

## AI-200 Exam Relevance

Observability is significantly reshaped for AI-200. The proprietary Application Insights SDK approach from AZ-204 is replaced by OpenTelemetry as the primary instrumentation standard. Azure Monitor remains the analysis backend, but the instrumentation layer is now vendor-neutral.

## What Changed from AZ-204

- AZ-204: Application Insights SDK, availability tests, custom telemetry
- AI-200: OpenTelemetry SDK (vendor-neutral), Azure Monitor as backend, AI-specific metrics
- OpenTelemetry is entirely new -- traces, metrics, and logs via the OTel specification
```

---

## Block 6: Migrate Containerized Solutions to Container Registry + Container Apps

### Task 6.1: Move ACR content to container-registry

The containerized-solutions notes.md has three clear sections: ACR (section 1), ACI (section 2), Container Apps (section 3). ACR content goes to `01-container-registry/`. We move the full files first, then they will be narrowed in content by later chunks.

- [ ] Run:
```bash
cd /Users/martino/Work/github/azure-developer-associate
# Move the notes and all standard files -- they contain all three services
# We'll keep copies and narrow content in later chunks
# For now, copy the whole notes to container-registry (ACR is primary)
cp 01-compute-solutions/01-containerized-solutions/notes.md 01-container-hosting/01-container-registry/notes.md
cp 01-compute-solutions/01-containerized-solutions/cheat-sheet.md 01-container-hosting/01-container-registry/cheat-sheet.md
cp 01-compute-solutions/01-containerized-solutions/practice-questions.md 01-container-hosting/01-container-registry/practice-questions.md
cp 01-compute-solutions/01-containerized-solutions/hands-on-lab.md 01-container-hosting/01-container-registry/hands-on-lab.md
```

Note: We use `cp` instead of `git mv` because the same source files are needed for container-apps too. The originals will be removed in the cleanup block.

### Task 6.2: Move ACR code example

- [ ] Run:
```bash
cd /Users/martino/Work/github/azure-developer-associate
cp 01-compute-solutions/01-containerized-solutions/code-examples/acr-tasks.cs 01-container-hosting/01-container-registry/code-examples/acr-tasks.cs
```

### Task 6.3: Create container-registry README

- [ ] Create `01-container-hosting/01-container-registry/README.md`:

```markdown
# Azure Container Registry (ACR)

## Learning Path 1: Container Hosting

### Overview

Azure Container Registry is a managed Docker registry for storing and managing container images. ACR Tasks provide cloud-based image building without local Docker installations.

### AI-200 Relevance

ACR is the foundation for all container-based AI workloads. Every Container Apps, AKS, and App Service container deployment pulls images from ACR.

### Learning Objectives

1. Understand ACR service tiers and feature differences
2. Build images using ACR Tasks (quick tasks, triggered tasks, multi-step tasks)
3. Configure authentication methods for different scenarios
4. Implement geo-replication for multi-region deployments

### Study Materials

| File | Description |
|------|-------------|
| [notes.md](notes.md) | ACR study notes (includes ACI and Container Apps -- to be narrowed in Chunk 2) |
| [code-examples/acr-tasks.cs](code-examples/acr-tasks.cs) | ACR SDK examples |
| [practice-questions.md](practice-questions.md) | Practice questions |
| [hands-on-lab.md](hands-on-lab.md) | Lab exercises |
| [cheat-sheet.md](cheat-sheet.md) | Quick reference |

### Microsoft Learn

- [Manage container images in Azure Container Registry](https://learn.microsoft.com/en-us/training/modules/publish-container-image-to-azure-container-registry/)
```

### Task 6.4: Copy Container Apps content

- [ ] Run:
```bash
cd /Users/martino/Work/github/azure-developer-associate
cp 01-compute-solutions/01-containerized-solutions/notes.md 01-container-hosting/03-container-apps/notes.md
cp 01-compute-solutions/01-containerized-solutions/cheat-sheet.md 01-container-hosting/03-container-apps/cheat-sheet.md
cp 01-compute-solutions/01-containerized-solutions/practice-questions.md 01-container-hosting/03-container-apps/practice-questions.md
cp 01-compute-solutions/01-containerized-solutions/hands-on-lab.md 01-container-hosting/03-container-apps/hands-on-lab.md
cp 01-compute-solutions/01-containerized-solutions/code-examples/container-apps.cs 01-container-hosting/03-container-apps/code-examples/container-apps.cs
```

### Task 6.5: Create container-apps README

- [ ] Create `01-container-hosting/03-container-apps/README.md`:

```markdown
# Azure Container Apps

## Learning Path 1: Container Hosting

### Overview

Azure Container Apps is a serverless container platform built on Kubernetes (KEDA, Envoy, Dapr). It provides event-driven scaling, ingress management, and microservice communication without direct Kubernetes API access.

### AI-200 Relevance

Container Apps is a primary deployment target for AI applications that need event-driven scaling (e.g., scaling based on queue depth for AI inference requests) and Dapr integration for microservice communication.

### Learning Objectives

1. Create and manage Container Apps environments
2. Configure scaling rules (HTTP, event-driven, CPU/memory)
3. Implement revision management and traffic splitting
4. Use Dapr for service-to-service communication
5. Configure ingress, secrets, and authentication

### Study Materials

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Container Apps study notes (includes ACR and ACI -- to be narrowed in Chunk 2) |
| [code-examples/container-apps.cs](code-examples/container-apps.cs) | Container Apps SDK examples |
| [practice-questions.md](practice-questions.md) | Practice questions |
| [hands-on-lab.md](hands-on-lab.md) | Lab exercises |
| [cheat-sheet.md](cheat-sheet.md) | Quick reference |

### Microsoft Learn

- [Implement Azure Container Apps](https://learn.microsoft.com/en-us/training/modules/implement-azure-container-apps/)
```

---

## Block 7: Migrate App Service Web Apps to App Service Containers

### Task 7.1: Copy app-service-web-apps content

- [ ] Run:
```bash
cd /Users/martino/Work/github/azure-developer-associate
cp 01-compute-solutions/02-app-service-web-apps/notes.md 01-container-hosting/02-app-service-containers/notes.md
cp 01-compute-solutions/02-app-service-web-apps/cheat-sheet.md 01-container-hosting/02-app-service-containers/cheat-sheet.md
cp 01-compute-solutions/02-app-service-web-apps/practice-questions.md 01-container-hosting/02-app-service-containers/practice-questions.md
cp 01-compute-solutions/02-app-service-web-apps/hands-on-lab.md 01-container-hosting/02-app-service-containers/hands-on-lab.md
cp -r 01-compute-solutions/02-app-service-web-apps/code-examples/* 01-container-hosting/02-app-service-containers/code-examples/
```

### Task 7.2: Create app-service-containers README

- [ ] Create `01-container-hosting/02-app-service-containers/README.md`:

```markdown
# App Service Container Deployment

## Learning Path 1: Container Hosting

### Overview

Azure App Service supports deploying custom container images alongside traditional code deployments. This module focuses specifically on container deployment to App Service -- the simplest path for running containerized AI applications in Azure.

### AI-200 Relevance

App Service container deployment is the easiest way to host a containerized AI model endpoint. It provides managed TLS, custom domains, deployment slots, and autoscaling without Kubernetes complexity.

### Learning Objectives

1. Deploy custom containers to App Service (Linux)
2. Configure multi-container deployments with Docker Compose
3. Set up continuous deployment from ACR
4. Configure deployment slots for blue/green deployments
5. Manage application settings and connection strings

### Study Materials

| File | Description |
|------|-------------|
| [notes.md](notes.md) | App Service notes (full AZ-204 scope -- to be narrowed to containers in Chunk 2) |
| [code-examples/](code-examples/) | Configuration and deployment examples |
| [practice-questions.md](practice-questions.md) | Practice questions |
| [hands-on-lab.md](hands-on-lab.md) | Lab exercises |
| [cheat-sheet.md](cheat-sheet.md) | Quick reference |

### Microsoft Learn

- [Deploy a containerized app to Azure App Services](https://learn.microsoft.com/en-us/training/modules/deploy-run-container-app-service/)
```

---

## Block 8: Migrate Azure Functions to Backend Services

### Task 8.1: Move azure-functions to backend-services

- [ ] Run:
```bash
cd /Users/martino/Work/github/azure-developer-associate
git mv 01-compute-solutions/03-azure-functions/notes.md 05-backend-services/03-azure-functions/notes.md
git mv 01-compute-solutions/03-azure-functions/cheat-sheet.md 05-backend-services/03-azure-functions/cheat-sheet.md
git mv 01-compute-solutions/03-azure-functions/practice-questions.md 05-backend-services/03-azure-functions/practice-questions.md
git mv 01-compute-solutions/03-azure-functions/hands-on-lab.md 05-backend-services/03-azure-functions/hands-on-lab.md
git mv 01-compute-solutions/03-azure-functions/README.md 05-backend-services/03-azure-functions/README.md
git mv 01-compute-solutions/03-azure-functions/code-examples/bindings.cs 05-backend-services/03-azure-functions/code-examples/bindings.cs
git mv 01-compute-solutions/03-azure-functions/code-examples/durable-functions.cs 05-backend-services/03-azure-functions/code-examples/durable-functions.cs
git mv 01-compute-solutions/03-azure-functions/code-examples/triggers.cs 05-backend-services/03-azure-functions/code-examples/triggers.cs
```

### Task 8.2: Update azure-functions README header

- [ ] In `05-backend-services/03-azure-functions/README.md`, change the first line from the original AZ-204 header to:

```markdown
# Azure Functions

## Learning Path 5: Backend Services
```

Keep the rest of the content. The detailed content reshape happens in later chunks.

---

## Block 9: Migrate Service Bus to Backend Services

### Task 9.1: Move message-based-solutions to service-bus

- [ ] Run:
```bash
cd /Users/martino/Work/github/azure-developer-associate
git mv 05-connect-consume-services/03-message-based-solutions/notes.md 05-backend-services/01-service-bus/notes.md
git mv 05-connect-consume-services/03-message-based-solutions/cheat-sheet.md 05-backend-services/01-service-bus/cheat-sheet.md
git mv 05-connect-consume-services/03-message-based-solutions/practice-questions.md 05-backend-services/01-service-bus/practice-questions.md
git mv 05-connect-consume-services/03-message-based-solutions/hands-on-lab.md 05-backend-services/01-service-bus/hands-on-lab.md
git mv 05-connect-consume-services/03-message-based-solutions/README.md 05-backend-services/01-service-bus/README.md
git mv 05-connect-consume-services/03-message-based-solutions/code-examples/service-bus.cs 05-backend-services/01-service-bus/code-examples/service-bus.cs
git mv 05-connect-consume-services/03-message-based-solutions/code-examples/queue-storage.cs 05-backend-services/01-service-bus/code-examples/queue-storage.cs
```

### Task 9.2: Update service-bus README header

- [ ] In `05-backend-services/01-service-bus/README.md`, change the first line to:

```markdown
# Service Bus and Message-Based Solutions

## Learning Path 5: Backend Services
```

---

## Block 10: Migrate Event Grid to Backend Services

### Task 10.1: Create Event Grid files from event-based-solutions (Event Grid portion only)

The Event Grid content stays in the main guide. We need to create Event Grid files with the Event Grid portions only.

- [ ] Create `05-backend-services/02-event-grid/notes.md` with sections 1 and 2 from the original event-based-solutions notes (events vs messages, and all of Event Grid):

```markdown
# Azure Event Grid -- Study Notes

## 1. Events vs Messages

Understanding the distinction is fundamental for choosing the right Azure service.

### Events

- **Lightweight notification** that something happened (a state change)
- The publisher has **no expectation** about how the event is handled
- The event contains information **about what happened**, but not necessarily the full data
- Examples: "A blob was created," "A VM was deallocated"
- **Fire-and-forget** model
- Consumers decide independently what to do (or nothing at all)

### Messages

- **Raw data** produced by one service to be consumed or stored by another
- The publisher has an **expectation** that the consumer processes the message
- Contains the **actual data** needed for processing (e.g., an order to fulfill)
- Often involves a **contract** between publisher and consumer
- Examples: "Process this order," "Send this email"

### When to Use Which

| Criteria | Events (Event Grid) | Messages (Service Bus / Queue Storage) |
|----------|--------------------|-----------------------------------------|
| Purpose | Notify about state changes | Deliver data for processing |
| Publisher expectation | None | Consumer must process |
| Data | Metadata about what happened | Full payload |
| Pattern | Reactive programming | Command / task processing |
| Delivery | At-least-once | At-least-once (with dedup options) |

---

## 2. Azure Event Grid

Azure Event Grid is a fully managed event routing service that enables event-driven architectures using a publish-subscribe model.

### 2.1 Core Concepts

- **Events** -- What happened. The smallest unit of information. Each event is self-contained.
- **Event Sources** -- Where the event originated (Azure service, custom app, third-party SaaS).
- **Topics** -- The endpoint where event sources send events.
  - **System Topics** -- Built-in topics provided by Azure services. You subscribe to them; you don't create them.
  - **Custom Topics** -- Application and third-party topics. You create these for your own events.
  - **Partner Topics** -- Third-party SaaS providers publish events through these.
  - **Domains** -- Management tool for large numbers of custom topics (up to 100,000 topics per domain).
- **Event Subscriptions** -- The mechanism to route events to handlers.
- **Event Handlers** -- The destination that processes the event.

### 2.2 Event Schemas

Event Grid supports two schemas:

#### EventGridEvent Schema

```json
{
  "id": "unique-id",
  "topic": "/subscriptions/{sub-id}/resourceGroups/{rg}/providers/...",
  "subject": "/blobServices/default/containers/{container}/blobs/{blob}",
  "eventType": "Microsoft.Storage.BlobCreated",
  "eventTime": "2024-01-15T12:00:00.0000000Z",
  "data": { ... },
  "dataVersion": "1.0",
  "metadataVersion": "1"
}
```

#### CloudEvents v1.0 Schema

```json
{
  "specversion": "1.0",
  "id": "unique-id",
  "source": "/subscriptions/{sub-id}/resourceGroups/{rg}/providers/...",
  "type": "Microsoft.Storage.BlobCreated",
  "time": "2024-01-15T12:00:00.0000000Z",
  "subject": "/blobServices/default/containers/{container}/blobs/{blob}",
  "datacontenttype": "application/json",
  "data": { ... }
}
```

Key differences: `source` instead of `topic`, `type` instead of `eventType`, `time` instead of `eventTime`.

### 2.3 Event Filtering

Three types of filtering:

- **Event Type Filtering** -- Filter by event types
- **Subject Filtering** -- Filter by subject prefix/suffix (case-sensitive)
- **Advanced Filtering** -- Filter on data fields (NumberGreaterThan, StringContains, BoolEquals, etc.)

**Limits:** 25 advanced filters per subscription, 5 values per filter, 512 char max for string values.

### 2.4 Event Delivery and Retry

- **Max delivery attempts:** 30 (default), range 1-30
- **Event TTL:** 1440 min / 24h (default), range 1-1440
- **Retry schedule:** Exponential backoff (10s, 30s, 1min, 5min, 10min, 30min, 1hr)
- **Non-retryable:** 400, 403, 413
- **Dead-lettering:** Must be explicitly configured (Blob Storage container)

### 2.5 Custom Topics

- Each custom topic gets an endpoint URL and access keys (key1, key2)
- Publishers send events via HTTP POST
- Topic names must be unique within region and resource group

### 2.6 Event Domains

- Up to 100,000 topics per domain
- Up to 500 event subscriptions per topic
- Use case: multi-tenant applications

### 2.7 System Topics

Common system event sources: Azure Storage, App Configuration, Container Registry, IoT Hub, Key Vault, Service Bus.

### 2.8 Event Handlers

Azure Functions, Event Hubs, Queue Storage, Webhooks, Hybrid Connections, Service Bus, Logic Apps, Power Automate.

### 2.9 Security

- **Webhook validation:** Synchronous (return validationResponse) or asynchronous (GET validationUrl within 5 min)
- **Publishing auth:** Access keys (`aeg-sas-key`), SAS tokens (`aeg-sas-token`), Microsoft Entra (`EventGrid Data Sender` role)
- **Delivery auth:** Entra tokens, query parameters, custom headers

### 2.10 Input and Output Mapping

- Input mapping: map custom fields to Event Grid schema
- Output mapping: each subscription can specify its own output schema
```

### Task 10.2: Move Event Grid code example

- [ ] Run:
```bash
cd /Users/martino/Work/github/azure-developer-associate
git mv 05-connect-consume-services/02-event-based-solutions/code-examples/event-grid.cs 05-backend-services/02-event-grid/code-examples/event-grid.cs
```

### Task 10.3: Create Event Grid cheat-sheet, practice-questions, hands-on-lab, README

- [ ] Create `05-backend-services/02-event-grid/cheat-sheet.md` with the Event Grid portions from the original cheat-sheet (Event Grid schema fields, filter types, retry policy, webhook validation, authentication headers, and Event Grid gotchas):

```markdown
# Cheat Sheet -- Azure Event Grid

## Event Grid Event Schema Fields

### EventGridEvent

| Field | Description | Set By |
|-------|-------------|--------|
| `id` | Unique event identifier | Publisher |
| `topic` | Full resource path | Event Grid (system) or Publisher (custom) |
| `subject` | Event subject path | Publisher |
| `eventType` | Registered event type | Publisher |
| `eventTime` | UTC time event generated | Publisher |
| `data` | Event payload | Publisher |
| `dataVersion` | Data schema version | Publisher |
| `metadataVersion` | Metadata schema version | Event Grid (always "1") |

### CloudEvents v1.0

| Field | Maps to EventGridEvent | Required |
|-------|----------------------|----------|
| `specversion` | (none, always "1.0") | Yes |
| `id` | `id` | Yes |
| `source` | `topic` | Yes |
| `type` | `eventType` | Yes |
| `time` | `eventTime` | No |
| `subject` | `subject` | No |
| `datacontenttype` | (none) | No |
| `data` | `data` | No |

---

## Filter Types

| Filter Type | Property | Example |
|------------|----------|---------|
| **Event Type** | `includedEventTypes` | `["Microsoft.Storage.BlobCreated"]` |
| **Subject Prefix** | `subjectBeginsWith` | `/blobServices/default/containers/images/` |
| **Subject Suffix** | `subjectEndsWith` | `.jpg` |
| **Advanced** | Various operators | `data.quantity > 100` |

**Limits:** 25 advanced filters per subscription, 5 values per filter, 512 char max.

---

## Retry Policy

| Setting | Default | Range |
|---------|---------|-------|
| Max delivery attempts | 30 | 1-30 |
| Event TTL | 1440 min (24h) | 1-1440 min |

**Non-retryable:** 400, 403, 413 | **Retryable:** 429, 5xx

---

## Webhook Validation

1. Event Grid sends `SubscriptionValidationEvent` with `validationCode` and `validationUrl`
2. **Sync:** Return `{ "validationResponse": "<code>" }`
3. **Async:** GET the `validationUrl` within 5 minutes
4. Azure Functions with EventGridTrigger handle this automatically

---

## Authentication Headers

| Method | Header | Value |
|--------|--------|-------|
| Access Key | `aeg-sas-key` | Raw key value |
| SAS Token | `aeg-sas-token` | `r={resource}&e={expiry}&s={signature}` |
| Entra ID | `Authorization` | `Bearer <token>` (role: EventGrid Data Sender) |

---

## SDK Classes (Azure.Messaging.EventGrid)

| Class | Purpose |
|-------|---------|
| `EventGridPublisherClient` | Publish events to a topic |
| `EventGridEvent` | Represents an EventGridEvent schema event |
| `CloudEvent` | Represents a CloudEvents v1.0 schema event |

---

## Exam Gotchas

1. **Dead-lettering is NOT automatic.** Must configure Blob Storage container on subscription.
2. **CloudEvents uses `source` (not `topic`) and `type` (not `eventType`).**
3. **Max event size is 1 MB**, individual EventGridEvent limited to 64 KB.
4. **400, 403, 413 are non-retryable.** Events are immediately dead-lettered or dropped.
5. **System topics are created implicitly** when you create a subscription to an Azure resource.
6. **Event Grid delivers as HTTP POST.** Handler must return 200-level within 60 seconds.
```

- [ ] Create `05-backend-services/02-event-grid/practice-questions.md` with the Event Grid questions (Q1-Q4, Q9, Q10, Q12, Q14) from the original:

```markdown
# Practice Questions -- Azure Event Grid

## Question 1

You are developing an application that publishes events to an Azure Event Grid custom topic. The events must conform to the CloudEvents v1.0 schema. Which property replaces the `topic` property from EventGridEvent?

A. `subject`
B. `source`
C. `type`
D. `specversion`

<details>
<summary>Answer</summary>

**B. `source`**

In CloudEvents v1.0, `source` replaces `topic`, `type` replaces `eventType`, and `time` replaces `eventTime`.
</details>

---

## Question 2

You subscribe to Event Grid events using a webhook endpoint. During subscription creation, the endpoint returns HTTP 200 but does not include the `validationResponse`. What happens?

A. The subscription is created successfully
B. The subscription creation fails
C. Event Grid retries validation 30 times
D. Event Grid waits 5 minutes for async validation via the validationUrl

<details>
<summary>Answer</summary>

**D. Event Grid waits 5 minutes for the async validation via the validationUrl**

When sync validation fails, Event Grid falls back to async: the endpoint owner can GET the `validationUrl` within 5 minutes.
</details>

---

## Question 3

You need to filter Event Grid events for blobs created in the `images` container with a `.png` extension. Which filter configuration is correct?

A. Event type: `BlobCreated`, Subject begins with: `/blobServices/default/containers/images/`, Subject ends with: `.png`
B. Advanced filter: `data.url` StringContains `images` AND StringEndsWith `.png`
C. Subject begins with: `images`, Subject ends with: `.png`
D. Advanced filter: `data.contentType` StringEquals `image/png`

<details>
<summary>Answer</summary>

**A.** Using event type filter plus `subjectBeginsWith` with the full container path and `subjectEndsWith` with `.png` is the correct and most efficient approach.
</details>

---

## Question 4

You configure an Event Grid subscription with max delivery attempts = 10 and TTL = 30 minutes. An event fails with HTTP 500 on every attempt. After 10 attempts (20 minutes elapsed), what happens?

A. Retries continue until 30 minutes
B. Event is dead-lettered (if configured) or dropped
C. Event is placed in dead-letter queue automatically
D. Event Grid switches to a different endpoint

<details>
<summary>Answer</summary>

**B.** Event Grid stops retrying when **either** limit is hit first. Here, max attempts (10) is reached before TTL (30 min). Dead-lettering must be explicitly configured.
</details>

---

## Question 5

An Event Grid subscription has this advanced filter: `NumberGreaterThan` on `data.quantity` with value 100. An event arrives with `quantity: 100`. Is it delivered?

A. Yes, 100 >= 100
B. No, 100 is not > 100
C. Yes, advanced filters use inclusive comparison
D. No, the key path is invalid

<details>
<summary>Answer</summary>

**B.** `NumberGreaterThan` is strict (>), not >=. Use `NumberGreaterThanOrEquals` to include 100.
</details>

---

## Question 6

You need to publish events to an Event Grid custom topic with time-limited authentication without sharing the access key. What should you use?

A. Microsoft Entra managed identity
B. SAS token in the `aeg-sas-token` header
C. Access key in the `aeg-sas-key` header
D. OAuth 2.0 bearer token

<details>
<summary>Answer</summary>

**B.** SAS tokens are generated from the access key with an expiration, providing time-limited access without exposing the key.
</details>

---

## Question 7

A Storage account has two Event Grid subscriptions: A filters for `BlobCreated`, B accepts all types. A blob is created. How many deliveries?

A. Once (to A or B)
B. Twice (once to each)
C. Once (to A, more specific)
D. Zero (subscriptions conflict)

<details>
<summary>Answer</summary>

**B.** Event Grid fans out. Each subscription independently evaluates events against its filters. Both match, so the event is delivered to both.
</details>

---

## Question 8

Which HTTP status codes cause Event Grid to immediately dead-letter an event without retrying?

A. 400, 403, 413
B. 404, 408, 500
C. 429, 500, 503
D. 400, 404, 500

<details>
<summary>Answer</summary>

**A.** 400, 403, and 413 are non-retryable. 429 and 5xx are retried with exponential backoff.
</details>
```

- [ ] Create `05-backend-services/02-event-grid/hands-on-lab.md` with Lab 1 from the original event-based-solutions hands-on-lab:

```markdown
# Hands-On Lab -- Azure Event Grid

## Prerequisites

- Azure subscription
- Azure CLI installed
- .NET 8 SDK installed

---

## Lab: Create Event Grid Custom Topic and Subscribe with Azure Function

### Objective

Create a custom Event Grid topic, deploy an Azure Function that handles events, and publish test events.

### Step 1: Set Up Variables

```bash
RESOURCE_GROUP="rg-eventgrid-lab"
LOCATION="eastus"
TOPIC_NAME="eg-topic-lab-$RANDOM"
FUNCTION_APP_NAME="func-eghandler-$RANDOM"
STORAGE_NAME="stfunceg$RANDOM"

az group create --name $RESOURCE_GROUP --location $LOCATION
```

### Step 2: Create the Event Grid Custom Topic

```bash
az eventgrid topic create \
  --name $TOPIC_NAME \
  --resource-group $RESOURCE_GROUP \
  --location $LOCATION \
  --input-schema eventgridschema

TOPIC_ENDPOINT=$(az eventgrid topic show \
  --name $TOPIC_NAME \
  --resource-group $RESOURCE_GROUP \
  --query "endpoint" --output tsv)

TOPIC_KEY=$(az eventgrid topic key list \
  --name $TOPIC_NAME \
  --resource-group $RESOURCE_GROUP \
  --query "key1" --output tsv)
```

### Step 3-7: Create Function, Subscribe, Publish, Verify

(See full lab steps in the study materials. The lab creates an Azure Function with EventGridTrigger, creates an event subscription, publishes test events, and verifies delivery.)

### Cleanup

```bash
az group delete --name $RESOURCE_GROUP --yes --no-wait
```
```

- [ ] Create `05-backend-services/02-event-grid/README.md`:

```markdown
# Azure Event Grid

## Learning Path 5: Backend Services

### Overview

Azure Event Grid is a fully managed event routing service using a publish-subscribe model. It enables reactive, event-driven architectures by routing events from Azure services and custom applications to handlers.

### AI-200 Relevance

Event Grid is used to trigger AI workflows in response to Azure resource events -- for example, triggering an Azure Function to process a document when it is uploaded to Blob Storage, or reacting to Cosmos DB change feed events.

### Learning Objectives

1. Understand Event Grid concepts (topics, subscriptions, handlers)
2. Implement event filtering (type, subject, advanced)
3. Configure retry policies and dead-lettering
4. Secure Event Grid with webhook validation and authentication
5. Work with both EventGridEvent and CloudEvents schemas

### Study Materials

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Event Grid study notes |
| [code-examples/event-grid.cs](code-examples/event-grid.cs) | Event Grid SDK examples |
| [practice-questions.md](practice-questions.md) | Practice questions |
| [hands-on-lab.md](hands-on-lab.md) | Lab exercises |
| [cheat-sheet.md](cheat-sheet.md) | Quick reference |

### Microsoft Learn

- [Explore Azure Event Grid](https://learn.microsoft.com/en-us/training/modules/azure-event-grid/)
```

---

## Block 11: Migrate Cosmos DB

### Task 11.1: Move cosmos-db content

- [ ] Run:
```bash
cd /Users/martino/Work/github/azure-developer-associate
git mv 02-azure-storage/01-cosmos-db/notes.md 02-cosmos-db/01-cosmos-nosql-ai/notes.md
git mv 02-azure-storage/01-cosmos-db/cheat-sheet.md 02-cosmos-db/01-cosmos-nosql-ai/cheat-sheet.md
git mv 02-azure-storage/01-cosmos-db/practice-questions.md 02-cosmos-db/01-cosmos-nosql-ai/practice-questions.md
git mv 02-azure-storage/01-cosmos-db/hands-on-lab.md 02-cosmos-db/01-cosmos-nosql-ai/hands-on-lab.md
git mv 02-azure-storage/01-cosmos-db/README.md 02-cosmos-db/01-cosmos-nosql-ai/README.md
git mv 02-azure-storage/01-cosmos-db/code-examples 02-cosmos-db/01-cosmos-nosql-ai/code-examples
```

### Task 11.2: Update cosmos-db README header

- [ ] In `02-cosmos-db/01-cosmos-nosql-ai/README.md`, change the first line to:

```markdown
# Cosmos DB NoSQL for AI

## Learning Path 2: Cosmos DB
```

Add a note after the header:

```markdown
> **Note:** This content is migrated from the AZ-204 study guide. It will be expanded with vector search and AI integration patterns in a later chunk.
```

---

## Block 12: Migrate Application Insights to Observability

### Task 12.1: Move application-insights content

- [ ] Run:
```bash
cd /Users/martino/Work/github/azure-developer-associate
git mv 04-monitor-troubleshoot/01-application-insights/notes.md 07-observability/02-logs-metrics-analysis/notes.md
git mv 04-monitor-troubleshoot/01-application-insights/cheat-sheet.md 07-observability/02-logs-metrics-analysis/cheat-sheet.md
git mv 04-monitor-troubleshoot/01-application-insights/practice-questions.md 07-observability/02-logs-metrics-analysis/practice-questions.md
git mv 04-monitor-troubleshoot/01-application-insights/hands-on-lab.md 07-observability/02-logs-metrics-analysis/hands-on-lab.md
git mv 04-monitor-troubleshoot/01-application-insights/README.md 07-observability/02-logs-metrics-analysis/README.md
git mv 04-monitor-troubleshoot/01-application-insights/code-examples 07-observability/02-logs-metrics-analysis/code-examples
```

### Task 12.2: Update logs-metrics-analysis README header

- [ ] In `07-observability/02-logs-metrics-analysis/README.md`, change the first line to:

```markdown
# Logs, Metrics, and Analysis

## Learning Path 7: Observability
```

Add a note:

```markdown
> **Note:** This content is migrated from the AZ-204 Application Insights module. It will be reshaped to focus on Azure Monitor as the analysis backend for OpenTelemetry data in a later chunk.
```

---

## Block 13: Create Placeholder READMEs for All New Topics

### Task 13.1: AKS Deployment placeholder

- [ ] Create `01-container-hosting/04-aks-deployment/README.md`:

```markdown
# AKS Deployment

## Learning Path 1: Container Hosting

> **Status:** Placeholder -- content will be added in Chunk 3.

### Overview

This module will cover Azure Kubernetes Service (AKS) cluster creation and workload deployment, including:

- AKS cluster creation and configuration
- Deploying containerized applications with kubectl and Helm
- Container image management with ACR integration
- AKS networking basics (kubenet, Azure CNI)
- Managed identity and RBAC for AKS

### AI-200 Relevance

AKS is new to the AI-200 exam (not in AZ-204). It reflects the shift toward production-grade container orchestration for AI workloads that need GPU nodes, custom operators, or fine-grained resource control.

### Microsoft Learn

- [Introduction to Azure Kubernetes Service](https://learn.microsoft.com/en-us/training/modules/intro-to-azure-kubernetes-service/)
- [Deploy an application on Azure Kubernetes Service](https://learn.microsoft.com/en-us/training/modules/aks-deploy-container-app/)
```

### Task 13.2: AKS Configuration placeholder

- [ ] Create `01-container-hosting/05-aks-configuration/README.md`:

```markdown
# AKS Configuration

## Learning Path 1: Container Hosting

> **Status:** Placeholder -- content will be added in Chunk 3.

### Overview

This module will cover AKS cluster configuration and operational concerns:

- Workload identity (pod identity for Azure resources)
- Persistent storage (Azure Disks, Azure Files, CSI drivers)
- Networking (ingress controllers, Network Policies, DNS)
- Node pools and autoscaling (cluster autoscaler, node pool scaling)
- Secrets management with Key Vault CSI driver

### Microsoft Learn

- [Configure Azure Kubernetes Service](https://learn.microsoft.com/en-us/training/modules/configure-azure-kubernetes-service/)
```

### Task 13.3: AKS Monitoring placeholder

- [ ] Create `01-container-hosting/06-aks-monitoring/README.md`:

```markdown
# AKS Monitoring

## Learning Path 1: Container Hosting

> **Status:** Placeholder -- content will be added in Chunk 3.

### Overview

This module will cover monitoring and observability for AKS clusters:

- Container Insights (Azure Monitor for containers)
- Prometheus metrics collection
- Grafana dashboards for AKS
- Log Analytics for container logs
- Alerting and diagnostics

### Microsoft Learn

- [Monitor Azure Kubernetes Service](https://learn.microsoft.com/en-us/azure/aks/monitor-aks)
```

### Task 13.4: PostgreSQL Fundamentals placeholder

- [ ] Create `03-postgresql-vector-search/01-postgresql-fundamentals/README.md`:

```markdown
# PostgreSQL Fundamentals

## Learning Path 3: PostgreSQL Vector Search

> **Status:** Placeholder -- content will be added in Chunk 4.

### Overview

This module will cover Azure Database for PostgreSQL Flexible Server:

- Server creation and configuration
- Connectivity and authentication (Entra ID, password)
- Database management and pgAdmin
- High availability and scaling
- Extensions management (enabling pgvector)

### Microsoft Learn

- [Introduction to Azure Database for PostgreSQL](https://learn.microsoft.com/en-us/training/modules/intro-to-postgres/)
```

### Task 13.5: pgvector Embeddings placeholder

- [ ] Create `03-postgresql-vector-search/02-pgvector-embeddings/README.md`:

```markdown
# pgvector Embeddings

## Learning Path 3: PostgreSQL Vector Search

> **Status:** Placeholder -- content will be added in Chunk 4.

### Overview

This module will cover storing and querying embeddings with pgvector:

- Installing and configuring the pgvector extension
- Creating vector columns and storing embeddings
- Generating embeddings with Azure OpenAI
- Basic similarity search (cosine, L2, inner product)
- Batch embedding insertion patterns

### Microsoft Learn

- [Use pgvector on Azure Database for PostgreSQL](https://learn.microsoft.com/en-us/azure/postgresql/flexible-server/how-to-use-pgvector)
```

### Task 13.6: Vector Search Optimization placeholder

- [ ] Create `03-postgresql-vector-search/03-vector-search-optimization/README.md`:

```markdown
# Vector Search Optimization

## Learning Path 3: PostgreSQL Vector Search

> **Status:** Placeholder -- content will be added in Chunk 4.

### Overview

This module will cover optimizing vector search performance:

- HNSW vs IVFFlat index types
- Index build parameters and tuning
- Query optimization and EXPLAIN ANALYZE
- Hybrid search (combining vector and full-text search)
- Scaling strategies for large embedding collections

### Microsoft Learn

- [Optimize performance using pgvector](https://learn.microsoft.com/en-us/azure/postgresql/flexible-server/how-to-optimize-performance-pgvector)
```

### Task 13.7: Redis Data Operations placeholder

- [ ] Create `04-azure-managed-redis/01-redis-data-operations/README.md`:

```markdown
# Redis Data Operations

## Learning Path 4: Azure Managed Redis

> **Status:** Placeholder -- content will be added in Chunk 4.

### Overview

This module will cover Azure Managed Redis fundamentals:

- Creating and configuring Azure Managed Redis
- Connection management (StackExchange.Redis)
- Data types (strings, hashes, lists, sets, sorted sets)
- Caching patterns (cache-aside, write-through, write-behind)
- TTL and eviction policies
- Session state management

### Microsoft Learn

- [Develop for Azure Cache for Redis](https://learn.microsoft.com/en-us/training/modules/develop-for-azure-cache-for-redis/)
```

### Task 13.8: Redis Event Messaging placeholder

- [ ] Create `04-azure-managed-redis/02-redis-event-messaging/README.md`:

```markdown
# Redis Event Messaging

## Learning Path 4: Azure Managed Redis

> **Status:** Placeholder -- content will be added in Chunk 4.

### Overview

This module will cover real-time messaging patterns with Redis:

- Pub/Sub messaging
- Redis Streams for event sourcing
- Consumer groups and message acknowledgment
- Real-time notification patterns for AI applications
- Integration with Azure Functions

### Microsoft Learn

- [Azure Managed Redis documentation](https://learn.microsoft.com/en-us/azure/azure-cache-for-redis/)
```

### Task 13.9: Redis Vector Storage placeholder

- [ ] Create `04-azure-managed-redis/03-redis-vector-storage/README.md`:

```markdown
# Redis Vector Storage

## Learning Path 4: Azure Managed Redis

> **Status:** Placeholder -- content will be added in Chunk 4.

### Overview

This module will cover using Redis as a vector store:

- RediSearch module for vector similarity search
- Storing embeddings in Redis (HASH and JSON types)
- Vector similarity algorithms (FLAT, HNSW)
- Hybrid queries (combining vector search with filtering)
- Performance considerations vs PostgreSQL pgvector

### Microsoft Learn

- [Vector similarity search with Azure Managed Redis](https://learn.microsoft.com/en-us/azure/azure-cache-for-redis/cache-overview-vector-similarity)
```

### Task 13.10: OpenTelemetry placeholder

- [ ] Create `07-observability/01-opentelemetry/README.md`:

```markdown
# OpenTelemetry

## Learning Path 7: Observability

> **Status:** Placeholder -- content will be added in Chunk 5.

### Overview

This module will cover OpenTelemetry (OTel) as the instrumentation standard for AI-200:

- OpenTelemetry concepts (traces, metrics, logs)
- OTel SDK setup for .NET applications
- Configuring exporters (Azure Monitor, OTLP)
- Custom spans and metrics for AI workloads
- Distributed tracing across microservices
- Correlation between AI model calls and application traces

### AI-200 Relevance

OpenTelemetry replaces the proprietary Application Insights SDK as the primary instrumentation approach. This is a significant change from AZ-204, reflecting the industry shift toward vendor-neutral observability.

### Microsoft Learn

- [OpenTelemetry with Azure Monitor](https://learn.microsoft.com/en-us/azure/azure-monitor/app/opentelemetry-overview)
```

---

## Block 14: Write Transition Article

### Task 14.1: Create the transition article

- [ ] Create `docs/az204-to-ai200-transition.md` with the following content:

```markdown
# From AZ-204 to AI-200: What Changed and Why

The Azure Developer Associate certification is getting a major overhaul. Here is what you need to know about the transition from AZ-204 to AI-200, what it means for your study plan, and how to make the most of your existing knowledge.

## The Big Picture

In early 2026, Microsoft announced the retirement of 11 Azure certifications, including the AZ-204: Developing Solutions for Microsoft Azure exam. The retirement date is **August 31, 2026**. In its place, Microsoft is introducing the **AI-200: Azure AI Cloud Developer Associate** certification.

This is not a simple rename. The AI-200 reflects a fundamental shift in what Microsoft believes an Azure developer needs to know. The message is clear: cloud development and AI development are converging, and the certification landscape is evolving to match.

The AZ-204 served developers well for years, testing skills in building CRUD-oriented cloud applications -- web apps, storage, messaging, monitoring. The AI-200 keeps many of those foundations but layers on the tools and patterns needed to build AI-powered applications: vector databases, container orchestration, vendor-neutral observability, and managed caching with AI capabilities.

## What Is AI-200?

**Full name:** AI-200: Azure AI Cloud Developer Associate

**Format:** The exam follows the same format as AZ-204 -- multiple choice, case studies, and scenario-based questions. Expect approximately 40-60 questions in a 100-minute window with a passing score around 700/1000 (Microsoft has not confirmed whether the scoring threshold changes).

**Timeline:**
- **Beta exam:** April 2026
- **General availability:** July 2026 (estimated)
- **AZ-204 retirement:** August 31, 2026

**Course:** The AI-200T00 instructor-led training course maps to seven learning paths that define the exam's scope.

The seven learning paths are:

1. **Container Hosting** -- ACR, App Service containers, Container Apps, AKS (deployment, configuration, monitoring)
2. **Cosmos DB** -- NoSQL API with vector search and AI integration
3. **PostgreSQL Vector Search** -- pgvector, HNSW indexes, hybrid search
4. **Azure Managed Redis** -- Data operations, event messaging, vector storage
5. **Backend Services** -- Service Bus, Event Grid, Azure Functions
6. **Secrets and Configuration** -- Key Vault, managed identities, App Configuration
7. **Observability** -- OpenTelemetry, Azure Monitor logs and metrics

## The Gap Analysis

Here is a visual breakdown of how AZ-204 topics map to AI-200:

| AZ-204 Topic | AI-200 Status | Details |
|-------------|---------------|---------|
| Azure Container Registry | **Kept** | Expanded with ACR Tasks depth |
| Azure Container Instances | **Dropped** | ACI is not in AI-200 scope |
| Azure Container Apps | **Kept + Expanded** | Deeper coverage of KEDA, Dapr, revisions |
| App Service Web Apps | **Narrowed** | Container deployment only (not code-based) |
| Azure Functions | **Kept** | Triggers, bindings, durable functions |
| Cosmos DB (NoSQL) | **Kept + Expanded** | Vector search added |
| Blob Storage | **Dropped** | Blob SDK is not tested |
| MSAL / Identity Platform | **Dropped** | Not in AI-200 scope |
| Microsoft Graph | **Dropped** | Not in AI-200 scope |
| Shared Access Signatures | **Dropped** | Not in AI-200 scope |
| Key Vault | **Kept** | Secrets, keys, managed identities |
| App Configuration | **Kept** | Feature flags, sentinel keys |
| Managed Identities | **Kept** | Extended to AKS workload identity |
| Application Insights | **Reshaped** | Replaced by OpenTelemetry + Azure Monitor |
| API Management | **Dropped** | Not in AI-200 scope |
| Event Grid | **Kept** | Event routing for AI workflows |
| Event Hubs | **Dropped** | Not in AI-200 scope |
| Service Bus | **Kept** | Messaging for AI workflows |
| AKS | **New** | Three modules: deployment, configuration, monitoring |
| PostgreSQL + pgvector | **New** | Vector search, embeddings, HNSW indexes |
| Azure Managed Redis | **New** | Data ops, pub/sub, vector storage |
| OpenTelemetry | **New** | Vendor-neutral instrumentation |

**Summary:** Of the original AZ-204 topics, roughly 60% carry forward (some expanded, some narrowed). About 25% are dropped entirely. And about 30% of AI-200 content is brand new.

## The Shift in Philosophy

The difference between AZ-204 and AI-200 is not just a list of topics added and removed. It represents a change in what "Azure developer" means.

**AZ-204 developer:** "Build and deploy cloud-native applications using Azure PaaS services."

**AI-200 developer:** "Build and deploy AI-powered cloud applications using Azure's AI and data infrastructure."

Here are the three biggest philosophical shifts:

### Vector databases are the new blob storage

AZ-204 tested Blob Storage SDK operations extensively -- tiers, lifecycle policies, SAS tokens. AI-200 replaces this with vector databases. You need to know how to store embeddings in Cosmos DB, PostgreSQL (pgvector), and Redis, and how to query them for similarity search. This is the storage primitive for RAG (Retrieval-Augmented Generation) patterns, which power the majority of enterprise AI applications.

### AKS joins the developer toolkit

AZ-204 kept developers at the Container Apps level -- serverless containers with no Kubernetes API exposure. AI-200 adds three full modules on AKS: deployment, configuration, and monitoring. The reason is practical: AI workloads often need GPU node pools, custom operators, or fine-grained resource control that Container Apps cannot provide. AKS is no longer just an infrastructure engineer's concern.

### OpenTelemetry replaces proprietary SDKs

AZ-204 taught the Application Insights SDK -- a Microsoft-specific instrumentation library. AI-200 replaces this with OpenTelemetry, the CNCF-backed open standard for distributed tracing, metrics, and logs. Azure Monitor still serves as the analysis backend, but the instrumentation layer is now vendor-neutral. This reflects the broader industry trend toward open standards and multi-cloud portability.

## What This Means for Your Study Plan

### If you already hold AZ-204

Good news: roughly 60% of your knowledge carries forward. Your understanding of Azure Functions, Service Bus, Event Grid, Key Vault, App Configuration, managed identities, Container Apps, and Cosmos DB basics all still apply.

**Your gap areas are:**
1. **AKS** (three modules) -- If you have not worked with Kubernetes, this is your biggest investment. Start with cluster creation and kubectl basics.
2. **PostgreSQL + pgvector** -- Learn the pgvector extension, HNSW indexes, and how to integrate with Azure OpenAI for embedding generation.
3. **Azure Managed Redis** -- If you used Azure Cache for Redis, the fundamentals carry over. Add vector storage and Streams.
4. **OpenTelemetry** -- Replace your Application Insights SDK knowledge with OTel concepts. The Azure Monitor exporter bridges the two worlds.

**Recommended timeline:** 3-4 weeks of focused study on the new topics, plus 1 week of review on carried-over topics.

### If you are currently studying for AZ-204

You have a decision to make. AZ-204 retires August 31, 2026. If you can pass it before then, the certification remains valid for its renewal cycle. If you are early in your studies, consider pivoting to AI-200 directly -- you will avoid studying topics that are about to become irrelevant (Blob Storage SDK, MSAL, Microsoft Graph, API Management, Event Hubs).

**If pivoting to AI-200:** Skip the dropped topics. Focus your remaining AZ-204 study time on the topics that carry forward (functions, messaging, secrets, containers, Cosmos DB). Then add the new AI-200 topics.

### If you are starting fresh

Start with AI-200 directly. There is no reason to study AZ-204 material at this point. Use the AI-200T00 course structure and this study guide as your foundation.

**Recommended 8-week study plan:**

| Week | Focus |
|------|-------|
| 1 | Container Registry + Container Apps basics |
| 2 | AKS deployment and configuration |
| 3 | Cosmos DB + PostgreSQL vector search |
| 4 | Azure Managed Redis |
| 5 | Backend services (Functions, Service Bus, Event Grid) |
| 6 | Secrets, configuration, managed identities |
| 7 | OpenTelemetry + Azure Monitor |
| 8 | Review, practice exams, hands-on labs |

## Resources

- **This study guide:** The repository you are reading is being restructured for AI-200 across five update chunks. Existing AZ-204 content that carries forward is already in place; new topics are being filled in progressively.
- **AI-200T00 course:** The official Microsoft instructor-led training course, available through Microsoft Learn and authorized training partners.
- **Microsoft Learn paths:** Free, self-paced learning paths aligned to each AI-200 domain will be published alongside the beta exam.
- **Beta exam registration:** Available through [Microsoft Learn](https://learn.microsoft.com/en-us/credentials/certifications/) once the beta opens in April 2026.
- **Archive:** Topics removed from AI-200 are preserved in this repo's [archive/az-204/](../archive/az-204/) directory if you need them for AZ-204 preparation before its retirement.
```

---

## Block 15: Rewrite Root README

### Task 15.1: Rewrite README.md

- [ ] Replace the contents of `/Users/martino/Work/github/azure-developer-associate/README.md` with:

```markdown
# Azure AI Cloud Developer Associate (AI-200) Study Guide

**Formerly AZ-204 -- restructured for AI-200 (beta April 2026, GA July 2026)**

Comprehensive study guide for the **Microsoft Certified: Azure AI Cloud Developer Associate** certification exam.

| Detail | Value |
|--------|-------|
| **Exam** | AI-200 |
| **Full Name** | Azure AI Cloud Developer Associate |
| **Replaces** | AZ-204 (retiring August 31, 2026) |
| **Level** | Intermediate |
| **Duration** | 100 minutes |
| **Format** | Multiple choice, case studies, scenario-based |
| **Beta** | April 2026 |
| **GA** | July 2026 (estimated) |
| **Course** | AI-200T00 |

## Study Plan (8 Weeks)

| Week | Learning Path | Focus |
|------|--------------|-------|
| 1 | [Container Hosting](01-container-hosting/) | ACR, App Service containers, Container Apps |
| 2 | [Container Hosting](01-container-hosting/) | AKS deployment, configuration, monitoring |
| 3 | [Cosmos DB](02-cosmos-db/) + [PostgreSQL](03-postgresql-vector-search/) | NoSQL + vector search with pgvector |
| 4 | [Azure Managed Redis](04-azure-managed-redis/) | Data operations, messaging, vector storage |
| 5 | [Backend Services](05-backend-services/) | Functions, Service Bus, Event Grid |
| 6 | [Secrets & Configuration](06-secrets-and-configuration/) | Key Vault, managed identities, App Configuration |
| 7 | [Observability](07-observability/) | OpenTelemetry, Azure Monitor, KQL |
| 8 | Review | Practice exams, hands-on labs, cheat sheets |

## Learning Paths

| # | Learning Path | Topics | Status |
|---|--------------|--------|--------|
| 1 | [Container Hosting](01-container-hosting/) | ACR, App Service Containers, Container Apps, AKS (x3) | Migrated + Placeholders |
| 2 | [Cosmos DB](02-cosmos-db/) | Cosmos DB NoSQL with vector search | Migrated (reshape pending) |
| 3 | [PostgreSQL Vector Search](03-postgresql-vector-search/) | Flexible Server, pgvector, HNSW indexes | Placeholder |
| 4 | [Azure Managed Redis](04-azure-managed-redis/) | Data operations, pub/sub, vector storage | Placeholder |
| 5 | [Backend Services](05-backend-services/) | Service Bus, Event Grid, Azure Functions | Migrated |
| 6 | [Secrets & Configuration](06-secrets-and-configuration/) | Key Vault, managed identities, App Configuration | Migrated |
| 7 | [Observability](07-observability/) | OpenTelemetry, logs/metrics analysis | Placeholder + Migrated |

## Topic File Structure

Each topic directory contains:

| File | Purpose |
|------|---------|
| `README.md` | Overview, learning objectives, AI-200 relevance |
| `notes.md` | Comprehensive study notes |
| `code-examples/` | Practical code snippets |
| `practice-questions.md` | Self-assessment questions with answers |
| `hands-on-lab.md` | Step-by-step lab exercises |
| `cheat-sheet.md` | Quick-reference for exam review |

## AZ-204 Archive

Topics removed from AI-200 are preserved in [`archive/az-204/`](archive/az-204/) for reference:
- API Management
- Blob Storage
- Event Hubs
- Microsoft Graph, SAS, and MSAL

See the [AZ-204 to AI-200 transition article](docs/az204-to-ai200-transition.md) for a detailed analysis of what changed and why.

## Official Resources

- [AI-200 Exam Page](https://learn.microsoft.com/en-us/credentials/certifications/) (available when beta opens)
- [AI-200T00 Training Course](https://learn.microsoft.com/en-us/training/) (available when beta opens)
- [Microsoft Learn Paths](https://learn.microsoft.com/en-us/credentials/certifications/)
- [Azure Documentation](https://learn.microsoft.com/en-us/azure/)

## Prerequisites

- At least 2 years of programming experience
- Proficiency with Azure SDKs, Azure CLI, and containerized applications
- Understanding of cloud concepts (AZ-900 recommended)
- Familiarity with AI concepts (embeddings, vector search, RAG patterns)
```

---

## Block 16: Clean Up Old Directories

### Task 16.1: Remove now-empty old directories

After all moves and copies, remove the old directory structure. Use `git rm -r` for directories that still have files (the ones we copied from rather than `git mv`-ed).

- [ ] Run:
```bash
cd /Users/martino/Work/github/azure-developer-associate

# Remove containerized-solutions (we copied, not moved)
git rm -r 01-compute-solutions/01-containerized-solutions/

# Remove app-service-web-apps (we copied, not moved)
git rm -r 01-compute-solutions/02-app-service-web-apps/

# Remove the now-empty 01-compute-solutions directory and its README
git rm 01-compute-solutions/README.md

# Remove 02-azure-storage (cosmos-db was git mv'd, blob-storage was git mv'd, only README remains)
git rm 02-azure-storage/README.md

# Remove 03-azure-security directory (auth was git mv'd, secure-solutions was git mv'd, only README remains)
git rm 03-azure-security/README.md

# Remove 04-monitor-troubleshoot (app-insights was git mv'd, only README remains)
git rm 04-monitor-troubleshoot/README.md

# Remove 05-connect-consume-services (api-mgmt was git mv'd, event-based has remnants, msg-based was git mv'd)
# The event-based-solutions directory may have remaining files (README, the files we extracted from)
git rm -r 05-connect-consume-services/02-event-based-solutions/README.md
git rm -r 05-connect-consume-services/02-event-based-solutions/notes.md
git rm -r 05-connect-consume-services/02-event-based-solutions/cheat-sheet.md
git rm -r 05-connect-consume-services/02-event-based-solutions/practice-questions.md
git rm -r 05-connect-consume-services/02-event-based-solutions/hands-on-lab.md
git rm 05-connect-consume-services/README.md
```

### Task 16.2: Verify clean directory state

- [ ] Run:
```bash
cd /Users/martino/Work/github/azure-developer-associate
# Verify no orphan old directories remain
ls -la 01-compute-solutions/ 2>/dev/null && echo "WARNING: 01-compute-solutions still exists"
ls -la 02-azure-storage/ 2>/dev/null && echo "WARNING: 02-azure-storage still exists"
ls -la 03-azure-security/ 2>/dev/null && echo "WARNING: 03-azure-security still exists"
ls -la 04-monitor-troubleshoot/ 2>/dev/null && echo "WARNING: 04-monitor-troubleshoot still exists"
ls -la 05-connect-consume-services/ 2>/dev/null && echo "WARNING: 05-connect-consume-services still exists"

# Check new structure exists
ls 01-container-hosting/ 02-cosmos-db/ 03-postgresql-vector-search/ 04-azure-managed-redis/ 05-backend-services/ 06-secrets-and-configuration/ 07-observability/ archive/az-204/ docs/
```

If any old directories still exist, remove them with `git rm -r`.

---

## Block 17: Stage and Commit

### Task 17.1: Stage all changes

- [ ] Run:
```bash
cd /Users/martino/Work/github/azure-developer-associate
git add -A
git status
```

Review the output. Confirm:
- All old directories are deleted
- All new directories have their files
- archive/ has the archived content
- docs/ has the transition article

### Task 17.2: Commit

- [ ] Run:
```bash
cd /Users/martino/Work/github/azure-developer-associate
git commit -m "$(cat <<'EOF'
Restructure repo from AZ-204 to AI-200 layout (Chunk 1: Foundation)

- Archive removed topics (API Management, Blob Storage, Event Hubs,
  Graph/SAS/MSAL) to archive/az-204/
- Split event-based-solutions into Event Grid (kept) and Event Hubs (archived)
- Split secure-solutions into Key Vault and App Configuration modules
- Archive authentication-authorization (Graph, SAS, MSAL not in AI-200)
- Create 7-learning-path directory structure with section READMEs
- Migrate existing content to new locations
- Create placeholder READMEs for new topics (AKS x3, PostgreSQL x3,
  Redis x3, OpenTelemetry)
- Write AZ-204 to AI-200 transition article
- Rewrite root README for AI-200
EOF
)"
```
