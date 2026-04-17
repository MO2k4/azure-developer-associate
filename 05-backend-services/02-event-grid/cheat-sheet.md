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
