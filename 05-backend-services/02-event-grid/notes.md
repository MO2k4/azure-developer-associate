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
