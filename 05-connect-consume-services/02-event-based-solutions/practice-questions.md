# Practice Questions -- Develop Event-Based Solutions

## Question 1

You are developing an application that publishes events to an Azure Event Grid custom topic. The events must conform to the CloudEvents v1.0 schema. Which property in a CloudEvent replaces the `topic` property found in the EventGridEvent schema?

A. `subject`
B. `source`
C. `type`
D. `specversion`

<details>
<summary>Answer</summary>

**B. `source`**

In the CloudEvents v1.0 schema, the `source` property replaces the `topic` property from the EventGridEvent schema. Similarly, `type` replaces `eventType`, and `time` replaces `eventTime`. The `subject` property exists in both schemas with the same purpose. The `specversion` field is unique to CloudEvents and indicates the specification version (always "1.0").
</details>

---

## Question 2

You need to subscribe to Azure Event Grid events using a webhook endpoint. During subscription creation, the endpoint returns an HTTP 200 but does not include the `validationResponse` in the response body. What happens?

A. The subscription is created successfully, and events are delivered immediately
B. The subscription creation fails, and no events are delivered
C. Event Grid retries the validation event up to 30 times
D. Event Grid waits 5 minutes for the async validation via the validationUrl

<details>
<summary>Answer</summary>

**D. Event Grid waits 5 minutes for the async validation via the validationUrl**

When the synchronous validation handshake fails (the endpoint doesn't return the validationResponse), Event Grid falls back to the asynchronous validation method. The validation event includes a `validationUrl` that the endpoint owner can call via GET within 5 minutes to complete the validation. If neither method succeeds, the subscription is not created.
</details>

---

## Question 3

Your Azure Function receives events from an Event Grid system topic for Azure Blob Storage. You need to filter events so that the function only processes events for blobs created in the `images` container with a `.png` extension. Which filter configuration should you use?

A. Event type filter: `Microsoft.Storage.BlobCreated`, Subject begins with: `/blobServices/default/containers/images/`, Subject ends with: `.png`
B. Event type filter: `Microsoft.Storage.BlobCreated`, Advanced filter: `data.url` StringContains `images` AND StringEndsWith `.png`
C. Subject begins with: `images`, Subject ends with: `.png`
D. Advanced filter: `data.contentType` StringEquals `image/png`

<details>
<summary>Answer</summary>

**A. Event type filter: `Microsoft.Storage.BlobCreated`, Subject begins with: `/blobServices/default/containers/images/`, Subject ends with: `.png`**

For Azure Storage events, the subject follows the pattern `/blobServices/default/containers/{container}/blobs/{blob}`. Using `subjectBeginsWith` with the container path and `subjectEndsWith` with `.png` is the correct approach. The event type filter ensures only blob creation events are processed. Option B would work functionally but is less efficient than using the built-in subject filtering. Option C is missing the event type filter and uses incorrect subject prefix (must include the full path). Option D filters by content type, not file extension.
</details>

---

## Question 4

You are configuring an Event Grid subscription with a retry policy. You set the maximum delivery attempts to 10 and the event time-to-live to 30 minutes. An event fails delivery with HTTP 500 on every attempt. What happens when the event has been retried 10 times but only 20 minutes have elapsed?

A. The event continues to be retried until 30 minutes have passed
B. The event is dead-lettered (if configured) or dropped after the 10th attempt
C. The event is placed in a dead-letter queue automatically
D. Event Grid switches to a different delivery endpoint

<details>
<summary>Answer</summary>

**B. The event is dead-lettered (if configured) or dropped after the 10th attempt**

Event Grid stops retrying when **either** limit is hit first. In this case, the maximum delivery attempts (10) is reached before the TTL (30 minutes), so the event stops being retried. If a dead-letter destination is configured on the subscription (an Azure Blob Storage container), the event is sent there. If no dead-letter destination is configured, the event is simply dropped. Dead-lettering is NOT automatic -- it must be explicitly configured.
</details>

---

## Question 5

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

## Question 6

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

## Question 7

You configure Azure Event Hubs Capture on an event hub. In what format are captured events stored?

A. JSON
B. CSV
C. Apache Avro
D. Parquet

<details>
<summary>Answer</summary>

**C. Apache Avro**

Event Hubs Capture stores data in Apache Avro format. Avro is a compact binary serialization format that includes an inline JSON schema, making it self-describing and efficient for storage. The captured files follow a naming convention based on namespace, event hub, partition, and time: `{Namespace}/{EventHub}/{PartitionId}/{Year}/{Month}/{Day}/{Hour}/{Minute}/{Second}`.
</details>

---

## Question 8

You are creating an EventProcessorClient for Azure Event Hubs. Which storage service is required for the checkpoint store?

A. Azure Queue Storage
B. Azure Table Storage
C. Azure Blob Storage
D. Azure Cosmos DB

<details>
<summary>Answer</summary>

**C. Azure Blob Storage**

`EventProcessorClient` requires an Azure Blob Storage container for storing checkpoints and managing partition ownership. The constructor takes a `BlobContainerClient` as its first parameter. Checkpoints record the last successfully processed event's position for each partition, allowing the processor to resume from the correct position after a restart.
</details>

---

## Question 9

An Event Grid subscription has the following advanced filter configured:

```json
{
  "advancedFilters": [
    {
      "operatorType": "NumberGreaterThan",
      "key": "data.quantity",
      "value": 100
    }
  ]
}
```

An event arrives with the following data: `{ "quantity": 100 }`. Will this event be delivered?

A. Yes, because 100 is greater than or equal to 100
B. No, because 100 is not greater than 100
C. Yes, because advanced filters use inclusive comparison by default
D. No, because the key path `data.quantity` is invalid

<details>
<summary>Answer</summary>

**B. No, because 100 is not greater than 100**

The `NumberGreaterThan` operator is a strict comparison (>), not greater-than-or-equal (>=). Since 100 is not greater than 100, the event does not match the filter and will not be delivered. To include events where quantity equals 100, use `NumberGreaterThanOrEquals`. The key path `data.quantity` is valid -- Event Grid uses dot notation to access nested properties in the event data.
</details>

---

## Question 10

You need to publish events to an Azure Event Grid custom topic. You want to use time-limited authentication without sharing the access key with the publisher. What should you use?

A. Microsoft Entra managed identity
B. SAS token in the `aeg-sas-token` header
C. Access key in the `aeg-sas-key` header
D. OAuth 2.0 bearer token

<details>
<summary>Answer</summary>

**B. SAS token in the `aeg-sas-token` header**

SAS tokens are generated from the access key and include an expiration time, providing time-limited access without exposing the actual access key. The SAS token is included in the `aeg-sas-token` HTTP header. Option C uses the access key directly, which doesn't meet the "without sharing the access key" requirement. Options A and D (Microsoft Entra) are valid authentication methods but the question specifically asks for time-limited authentication without sharing the key, which is the exact use case for SAS tokens.
</details>

---

## Question 11

Your Azure Event Hubs namespace uses the Standard tier with 4 throughput units. What is the maximum ingress rate?

A. 1 MB/s
B. 4 MB/s
C. 8 MB/s
D. 16 MB/s

<details>
<summary>Answer</summary>

**B. 4 MB/s**

In the Standard tier, each throughput unit provides 1 MB/s (or 1000 events per second) of ingress and 2 MB/s (or 4096 events per second) of egress. With 4 throughput units, the maximum ingress is 4 x 1 MB/s = 4 MB/s, and the maximum egress is 4 x 2 MB/s = 8 MB/s.
</details>

---

## Question 12

You have an Event Grid system topic for an Azure Storage account. You create two event subscriptions: Subscription A filters for `Microsoft.Storage.BlobCreated` events, and Subscription B filters for all event types. A new blob is created. How many times is the `BlobCreated` event delivered?

A. Once -- to either Subscription A or Subscription B
B. Twice -- once to each subscription
C. Once -- only to Subscription A because it is more specific
D. Zero -- the subscriptions conflict and cancel each other

<details>
<summary>Answer</summary>

**B. Twice -- once to each subscription**

Event Grid uses a fan-out model. Each event subscription independently evaluates events against its filters. The `BlobCreated` event matches both subscriptions (Subscription A filters for it explicitly, and Subscription B accepts all event types), so the event is delivered to both handler endpoints. Subscriptions do not compete or conflict with each other.
</details>

---

## Question 13

You are developing an application that sends events to Azure Event Hubs using the .NET SDK. You create an `EventDataBatch` and call `TryAdd()` to add an event, but it returns `false` on an empty batch. What is the most likely cause?

A. The event hub has reached its maximum partition count
B. The single event exceeds the maximum allowed message size
C. The producer client connection has timed out
D. The consumer group quota has been reached

<details>
<summary>Answer</summary>

**B. The single event exceeds the maximum allowed message size**

`TryAdd()` returns `false` when adding the event would cause the batch to exceed its maximum size. If `TryAdd()` returns `false` on an empty batch, it means the single event is larger than the maximum batch size (which defaults to the maximum message size for the event hub -- typically 1 MB for Standard tier). This is an error condition that should be handled by either reducing the event size or adjusting the batch options.
</details>

---

## Question 14

Which HTTP status codes cause Event Grid to immediately dead-letter an event (without retrying)?

A. 400, 403, 413
B. 404, 408, 500
C. 429, 500, 503
D. 400, 404, 500

<details>
<summary>Answer</summary>

**A. 400, 403, 413**

Event Grid considers certain HTTP status codes as non-retryable errors:
- **400 Bad Request** -- the event format is wrong
- **403 Forbidden** -- authentication/authorization failed
- **413 Request Entity Too Large** -- the event is too large for the endpoint

These status codes indicate permanent failures that retrying won't fix. The event is immediately dead-lettered (if configured) or dropped. Status codes like 429 (throttling) and 5xx (server errors) are retryable, and Event Grid will retry delivery according to the retry policy.
</details>

---

## Question 15

You are designing an event-driven architecture. You need a service that can ingest 2 million events per second from IoT devices, retain events for 7 days, and replay events from any point in the retention period. The data will be processed by multiple independent consumer applications. Which Azure service should you use?

A. Azure Event Grid
B. Azure Event Hubs
C. Azure Service Bus Queue
D. Azure Queue Storage

<details>
<summary>Answer</summary>

**B. Azure Event Hubs**

Azure Event Hubs is designed for high-throughput event ingestion (millions of events per second), supports configurable retention periods (up to 7 days on Standard, 90 days on Premium/Dedicated), and allows event replay by reading from any offset or timestamp. Multiple independent consumers can read the same stream using different consumer groups. Event Grid (A) doesn't retain events or support replay. Service Bus (C) and Queue Storage (D) delete messages after consumption and are designed for lower throughput command/task processing, not high-volume event streaming.
</details>
