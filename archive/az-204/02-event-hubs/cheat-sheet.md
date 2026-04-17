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
