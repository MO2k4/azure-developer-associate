# Develop Event-Based Solutions -- Study Notes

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
  - **System Topics** -- Built-in topics provided by Azure services (e.g., Azure Storage, Resource Groups). You subscribe to them; you don't create them.
  - **Custom Topics** -- Application and third-party topics. You create these for your own events.
  - **Partner Topics** -- Third-party SaaS providers publish events through these.
  - **Domains** -- Management tool for large numbers of custom topics (up to 100,000 topics per domain). Used in multi-tenant scenarios.
- **Event Subscriptions** -- The mechanism to route events to handlers. Subscriptions define which events to receive and where to send them.
- **Event Handlers** -- The destination that processes the event.

### 2.2 Event Schemas

Event Grid supports two schemas:

#### EventGridEvent Schema

The default/native schema. Each event contains:

```json
{
  "id": "unique-id",
  "topic": "/subscriptions/{sub-id}/resourceGroups/{rg}/providers/...",
  "subject": "/blobServices/default/containers/{container}/blobs/{blob}",
  "eventType": "Microsoft.Storage.BlobCreated",
  "eventTime": "2024-01-15T12:00:00.0000000Z",
  "data": {
    "api": "PutBlob",
    "contentType": "application/octet-stream",
    "contentLength": 512,
    "url": "https://storageaccount.blob.core.windows.net/container/file.txt"
  },
  "dataVersion": "1.0",
  "metadataVersion": "1"
}
```

Key fields:
- `id` -- Unique identifier for the event (publisher-provided)
- `topic` -- Full resource path to the event source (populated by Event Grid for system topics)
- `subject` -- Publisher-defined path to the event subject
- `eventType` -- One of the registered event types (e.g., `Microsoft.Storage.BlobCreated`)
- `eventTime` -- UTC time the event was generated
- `data` -- Event-specific payload (varies by event type)
- `dataVersion` -- Schema version of the data object (publisher-provided)
- `metadataVersion` -- Schema version of the event metadata (set by Event Grid, currently "1")

#### CloudEvents v1.0 Schema

An open standard (CNCF) schema. Increasingly preferred for interoperability.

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

Key differences from EventGridEvent:
- `source` instead of `topic`
- `type` instead of `eventType`
- `time` instead of `eventTime`
- `specversion` field (always "1.0")
- `datacontenttype` field
- No `dataVersion` or `metadataVersion`

**Exam tip:** You must configure the input schema when creating a custom topic. The input schema determines what format the publisher sends. Output schema is configured per subscription and can be different from input (Event Grid performs mapping).

### 2.3 Event Filtering

Event subscriptions support three types of filtering:

#### Event Type Filtering

Filter by one or more event types.

```json
"filter": {
  "includedEventTypes": [
    "Microsoft.Storage.BlobCreated",
    "Microsoft.Storage.BlobDeleted"
  ]
}
```

#### Subject Filtering

Filter by subject prefix and/or suffix.

```json
"filter": {
  "subjectBeginsWith": "/blobServices/default/containers/images/",
  "subjectEndsWith": ".jpg"
}
```

- `subjectBeginsWith` -- subject starts with this value
- `subjectEndsWith` -- subject ends with this value
- Both are **case-sensitive** by default

#### Advanced Filtering

Filter on data fields within the event payload. Supports operators:

- **NumberGreaterThan**, **NumberLessThan**, **NumberIn**, etc.
- **StringContains**, **StringBeginsWith**, **StringEndsWith**, **StringIn**, etc.
- **BoolEquals**
- **NumberNotIn**, **StringNotIn**, **StringNotContains**, etc.
- **IsNullOrUndefined**, **IsNotNull**

```json
"filter": {
  "advancedFilters": [
    {
      "operatorType": "NumberGreaterThan",
      "key": "data.contentLength",
      "value": 1024
    },
    {
      "operatorType": "StringContains",
      "key": "subject",
      "values": ["important"]
    }
  ]
}
```

**Limits:**
- Maximum of 25 advanced filters per subscription
- Maximum of 5 filter values per filter
- String values can be at most 512 characters

### 2.4 Event Delivery and Retry

#### Retry Policy

Event Grid retries delivery based on two configurable settings:

- **Maximum number of delivery attempts** (default: 30, range: 1-30)
- **Event time-to-live (TTL)** in minutes (default: 1440 = 24 hours, range: 1-1440)

If either limit is hit first, the event is either dead-lettered (if configured) or dropped.

#### Retry Schedule

Event Grid uses **exponential backoff** with randomization for HTTP 5xx errors and certain 4xx errors:

- Retry intervals: 10s, 30s, 1min, 5min, 10min, 30min, 1hr (then every hour up to TTL)

**Non-retryable status codes** (event is immediately dead-lettered or dropped):
- 400 Bad Request
- 413 Request Entity Too Large
- 403 Forbidden

#### Dead-Letter Events

- Events that cannot be delivered are sent to a **dead-letter destination** (Azure Blob Storage container)
- Dead-lettering must be explicitly configured on the subscription
- If no dead-letter destination is configured, failed events are dropped
- Dead-letter events include error information

#### Output Batching

Event Grid can batch events for delivery:
- **maxEventsPerBatch** -- Maximum events per batch (default: 1)
- **preferredBatchSizeInKilobytes** -- Target ceiling for batch size

### 2.5 Custom Topics

- You create custom topics for your own application events
- Each custom topic gets an **endpoint URL** and **access keys** (key1, key2)
- Publishers send events via HTTP POST to the topic endpoint
- Topic names must be unique within the region and resource group

### 2.6 Event Domains

- A management and routing construct for large-scale eventing scenarios
- A single domain can contain up to **100,000 topics**
- Each topic within a domain can have up to 500 event subscriptions
- Use case: multi-tenant applications where each tenant has its own topic
- All events are published to the domain endpoint with a `topic` property in the event

### 2.7 System Topics

Built-in topics for Azure services. Common system event sources:

| Source | Example Event Types |
|--------|-------------------|
| Azure Subscriptions | Resource created, deleted, updated, action taken |
| Resource Groups | Resource created, deleted, updated, action taken |
| Azure Storage | BlobCreated, BlobDeleted, BlobRenamed, BlobTierChanged |
| Azure App Configuration | KeyValueModified, KeyValueDeleted |
| Azure Container Registry | ImagePushed, ImageDeleted, ChartPushed |
| Azure IoT Hub | DeviceCreated, DeviceDeleted, DeviceConnected |
| Azure Key Vault | SecretNewVersionCreated, CertificateNewVersionCreated |
| Azure Maps | GeofenceEntered, GeofenceExited |
| Azure Media Services | JobStateChange, LiveEventEncoderConnected |
| Azure Service Bus | ActiveMessagesAvailable, DeadletterMessagesAvailable |

### 2.8 Event Handlers

Supported event handler destinations:

| Handler | Description |
|---------|-------------|
| **Azure Functions** | Serverless processing. Uses EventGridTrigger binding. |
| **Event Hubs** | Forward events into a streaming pipeline |
| **Queue Storage** | Buffer events for sequential processing |
| **Webhooks** | HTTP endpoint. Requires validation handshake. |
| **Hybrid Connections** | On-premises relay through Azure Relay |
| **Service Bus Queues/Topics** | Route events for ordered, transactional processing |
| **Logic Apps** | Visual workflow automation |
| **Power Automate** | Cloud-based workflow automation |

### 2.9 Security

#### Webhook Validation

When you create a subscription with a webhook endpoint, Event Grid sends a **validation event** to prove endpoint ownership:

**Synchronous handshake (preferred):**
1. Event Grid sends a `Microsoft.EventGrid.SubscriptionValidationEvent` containing a `validationCode`
2. Your endpoint must respond synchronously with `{ "validationResponse": "<validation-code>" }`
3. Only after successful validation is the subscription created

**Asynchronous handshake:**
1. Event Grid sends the same validation event with a `validationUrl`
2. Your endpoint sends a GET request to the `validationUrl` (valid for 5 minutes)
3. This is useful for third-party endpoints you don't control

**Azure Functions with EventGridTrigger handle validation automatically.**

#### Authentication for Publishing

- **Access keys** -- Two keys (key1, key2) for each custom topic. Include as `aeg-sas-key` header.
- **SAS tokens** -- Generate time-limited tokens from the access key. Include as `aeg-sas-token` header.
- **Microsoft Entra authentication** -- Use Azure RBAC roles:
  - `EventGrid Data Sender` -- publish events
  - `EventGrid Contributor` -- manage topics and subscriptions

#### Authentication for Event Delivery

For webhook destinations, Event Grid can include authentication:
- **Microsoft Entra tokens** in the `Authorization` header
- **Query parameters** or **custom headers** added to each delivery request

### 2.10 Batching and Output Mapping

#### Input Mapping

When your event data doesn't match the EventGridEvent or CloudEvents schema exactly, use **input mapping** to map your fields to the Event Grid schema fields:
- **Static values** -- assign a constant value
- **Dynamic mapping** -- map from a field in the incoming event

#### Output Mapping

Each subscription can independently specify its output schema:
- EventGridEvent schema
- CloudEvents v1.0 schema
- Custom input schema

This allows a single topic to serve subscribers expecting different schemas.

---

## 3. Azure Event Hubs

Azure Event Hubs is a big-data streaming platform and event ingestion service, capable of receiving and processing millions of events per second.

### 3.1 Core Concepts

- **Namespace** -- A management container (like a cluster) for one or more event hubs. Provides DNS-integrated network endpoints.
- **Event Hub** -- A specific event stream within a namespace (analogous to a Kafka topic). Contains one or more partitions.
- **Partitions** -- Ordered sequences of events held in an event hub. Enable parallel processing. Events are kept for a configurable retention period (1-90 days depending on tier).
- **Consumer Groups** -- A view (state, position, or offset) of an entire event hub. Enable multiple consuming applications to read the stream independently at their own pace. Default consumer group: `$Default`. Maximum 5 consumer groups on Basic tier, 20 on Standard, 100 on Premium/Dedicated.
- **Event Publishers/Producers** -- Any entity that sends data to an event hub. Can publish using AMQP 1.0, HTTPS, or Apache Kafka protocol.
- **Event Consumers/Receivers** -- Any entity that reads event data from an event hub. All consumers connect via AMQP 1.0 session.

### 3.2 Partitions

- Number of partitions is specified at creation (1-32 for Standard, up to 2000 for Dedicated)
- **Cannot be changed** after creation on Standard tier (can scale on Premium/Dedicated)
- Events within a partition are ordered; across partitions, no global ordering is guaranteed
- Each partition has its own sequence of offsets

**Partition key strategy:**
- If you specify a **partition key**, events with the same key are sent to the same partition
- Use partition keys when ordering matters for a subset of events (e.g., all events for a specific device or user)
- If no partition key is specified, events are distributed **round-robin** across partitions
- Direct partition addressing is possible but not recommended for most scenarios

### 3.3 Event Hubs Capture

Automatically captures streaming data to **Azure Blob Storage** or **Azure Data Lake Storage**.

Key characteristics:
- Captured in **Apache Avro** format (compact binary with inline JSON schema)
- Configurable by **time window** (1-15 minutes) and **size window** (10-500 MB)
- Works with any partition count
- No administrative overhead -- fully managed
- Naming convention: `{Namespace}/{EventHub}/{PartitionId}/{Year}/{Month}/{Day}/{Hour}/{Minute}/{Second}`

**Use case:** Long-term event archival, batch analytics, cold-path processing.

### 3.4 Scaling: Throughput, Processing, and Capacity Units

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

### 3.5 Event Hubs SDK (.NET)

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

### 3.6 Checkpointing and Offset Management

- An **offset** marks the position of an event within a partition
- **Checkpointing** is the process by which a consumer marks its position in a partition's event stream
- Checkpoints are stored in Azure Blob Storage (when using EventProcessorClient)
- Responsibility of the **consumer** to checkpoint
- If a consumer restarts, it resumes from the last checkpointed offset
- If no checkpoint exists, the consumer starts from the beginning or end of the partition (configurable)
- **Best practice:** Don't checkpoint after every event -- do it periodically (e.g., every N events or every T seconds) to balance reliability with performance

### 3.7 Event Hubs for Apache Kafka

- Event Hubs provides a **Kafka-compatible endpoint** (Standard tier and above)
- Kafka applications can connect to Event Hubs without code changes -- only config changes
- Supports Kafka protocol 1.0 and later
- Topic maps to Event Hub, Consumer Group maps to Consumer Group
- No need to run your own Kafka clusters
- Does NOT support Kafka Streams; use Azure Stream Analytics or Azure Functions instead

### 3.8 Schema Registry

- Centralized schema management for Event Hubs
- Stores schemas in **Avro**, **JSON**, or **custom** formats
- Provides namespace-level grouping of schemas with Schema Groups
- Supports compatibility modes: None, Backward, Forward, Full
- Integrated with Kafka and Event Hubs SDKs via serializers
- Producers and consumers can validate data against schemas at runtime

---

## 4. Event Grid vs Event Hubs vs Service Bus -- Comparison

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

### When to Use Which

- **Event Grid**: You need to react to state changes in Azure resources or your application. Fan-out to multiple subscribers. Serverless event routing.
- **Event Hubs**: You need to ingest millions of events per second. Time-series data, telemetry, log aggregation. Stream processing.
- **Service Bus**: You need reliable message delivery with ordering guarantees. Transactional processing. Request-reply patterns. Dead-letter queue management.

**They work together:** A common architecture pattern is:
1. **Event Hubs** ingests high-volume telemetry
2. **Event Grid** reacts to blob creation events when Event Hubs Capture writes files
3. **Service Bus** handles downstream command processing triggered by the analytics

---

## Key Points for the Exam

1. Event Grid uses **push** delivery; Event Hubs uses **pull** consumption
2. EventProcessorClient requires **Azure Blob Storage** for checkpoint store
3. Event Grid webhook endpoints must complete the **validation handshake**
4. Event Grid custom topics use `aeg-sas-key` or `aeg-sas-token` headers for authentication
5. Event Hubs partitions cannot be changed after creation on Standard tier
6. CloudEvents uses `source` and `type`; EventGridEvent uses `topic` and `eventType`
7. Dead-lettering in Event Grid requires explicit configuration with a Blob Storage container
8. Event Hubs Capture stores data in **Avro** format
9. Consumer groups allow multiple consumers to read the same stream independently
10. Advanced filters in Event Grid are limited to **25 per subscription** with **5 values per filter**
