# Cheat Sheet -- Develop Event-Based Solutions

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

## Event Grid Filter Types

| Filter Type | Property | Example |
|------------|----------|---------|
| **Event Type** | `includedEventTypes` | `["Microsoft.Storage.BlobCreated"]` |
| **Subject Prefix** | `subjectBeginsWith` | `/blobServices/default/containers/images/` |
| **Subject Suffix** | `subjectEndsWith` | `.jpg` |
| **Advanced: Number** | `NumberGreaterThan`, `NumberLessThan`, `NumberIn`, `NumberGreaterThanOrEquals`, `NumberLessThanOrEquals`, `NumberNotIn` | `data.quantity > 100` |
| **Advanced: String** | `StringContains`, `StringBeginsWith`, `StringEndsWith`, `StringIn`, `StringNotIn`, `StringNotContains`, `StringNotBeginsWith`, `StringNotEndsWith` | `data.name contains "test"` |
| **Advanced: Bool** | `BoolEquals` | `data.isActive == true` |
| **Advanced: Null** | `IsNullOrUndefined`, `IsNotNull` | `data.optionalField is null` |

**Limits:** 25 advanced filters per subscription, 5 values per filter, 512 char max for string values.

---

## Event Grid Retry Policy

| Setting | Default | Range |
|---------|---------|-------|
| Max delivery attempts | 30 | 1-30 |
| Event TTL | 1440 min (24h) | 1-1440 min |

**Non-retryable (immediate dead-letter):** 400, 403, 413

**Retryable (exponential backoff):** 429, 5xx

**Backoff schedule:** 10s, 30s, 1min, 5min, 10min, 30min, 1hr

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

### Event Grid (Azure.Messaging.EventGrid)

| Class | Purpose |
|-------|---------|
| `EventGridPublisherClient` | Publish events to a topic |
| `EventGridEvent` | Represents an EventGridEvent schema event |
| `CloudEvent` | Represents a CloudEvents v1.0 schema event |
| `AzureKeyCredential` | Auth with access key (`aeg-sas-key`) |
| `AzureSasCredential` | Auth with SAS token (`aeg-sas-token`) |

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

## Event Grid Webhook Validation

```
1. Subscription creation triggers validation event
2. Event Grid sends: SubscriptionValidationEvent { validationCode, validationUrl }
3. Option A (sync):  Return { "validationResponse": "<validationCode>" }
4. Option B (async): GET the validationUrl within 5 minutes
5. Azure Functions with EventGridTrigger handle this AUTOMATICALLY
```

---

## Event Grid Authentication Headers

| Method | Header | Value |
|--------|--------|-------|
| Access Key | `aeg-sas-key` | The raw key value |
| SAS Token | `aeg-sas-token` | `r={resource}&e={expiry}&s={signature}` |
| Entra ID | `Authorization` | `Bearer <token>` (role: EventGrid Data Sender) |

---

## Event Hubs Capture

- Format: **Apache Avro** (binary + inline JSON schema)
- Destinations: Azure Blob Storage, Azure Data Lake Storage (Gen1 or Gen2)
- Time window: 60-900 seconds
- Size window: 10 MB - 500 MB
- Naming: `{Namespace}/{EventHub}/{PartitionId}/{Year}/{Month}/{Day}/{Hour}/{Minute}/{Second}`
- Empty files are created even with no events (configurable: skip empty archives)

---

## Common Exam Gotchas

1. **EventProcessorClient requires Blob Storage** -- not Table Storage, not Queue Storage, not Cosmos DB. The constructor's first parameter is a `BlobContainerClient`.

2. **Partitions cannot be changed after creation** on Standard tier. Choose carefully. Premium and Dedicated tiers support dynamic scaling.

3. **Cannot set both PartitionKey AND PartitionId** on `CreateBatchOptions`. Setting both throws `InvalidOperationException`.

4. **Event Grid dead-lettering is NOT automatic.** You must explicitly configure a Blob Storage container on the subscription. Without it, failed events are dropped.

5. **CloudEvents uses `source` (not `topic`) and `type` (not `eventType`).** Know the field mapping between schemas.

6. **Event Grid maximum event size is 1 MB**, but each individual event in the EventGridEvent schema is limited to **64 KB**. Events larger than 64 KB are charged in 64 KB increments.

7. **`TryAdd()` returning false on an empty batch** means the single event exceeds the maximum message size -- it is not a transient error.

8. **Checkpoint frequency is a trade-off:** Too frequent = overhead and cost. Too infrequent = more reprocessing after failure. Best practice: every N events or every T seconds.

9. **Consumer groups are independent views**, not filters. Every consumer group receives ALL events. Filtering happens in your application code.

10. **Event Grid delivers events as HTTP POST**. The handler must return 200-level status within 60 seconds (default) or the delivery is considered failed.

11. **400, 403, 413 are non-retryable** in Event Grid. Events receiving these responses are immediately dead-lettered (or dropped). 429 and 5xx are retried.

12. **Event Hubs for Kafka** requires Standard tier or above. Basic tier does not support the Kafka endpoint.

13. **Auto-inflate** only scales UP throughput units, never down. Scaling down must be done manually.

14. **Advanced filters:** max 25 per subscription, max 5 values per filter. String values max 512 characters. Subject filters are case-sensitive.

15. **Event Grid system topics** are created implicitly when you create a subscription to an Azure resource. You don't create them separately (though you can register them explicitly for management purposes).
