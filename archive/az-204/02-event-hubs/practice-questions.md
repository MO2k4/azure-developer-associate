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
