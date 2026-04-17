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
