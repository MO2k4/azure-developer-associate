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
