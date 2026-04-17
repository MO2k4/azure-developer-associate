# Develop Message-Based Solutions - Study Notes

## Messages vs Events

### Messages
- Contain **raw data** produced by one component to be **consumed by another**
- The producer has an **expectation** about how the consumer will process the message
- There is a **contract** between the two sides
- Guaranteed delivery: the message must be processed at least once
- Examples: an order placed, a payment instruction, a file to process

### Events
- Lightweight **notifications** of a condition or state change
- The publisher has **no expectation** about how the event is handled
- The consumer decides what to do (or ignores it)
- Examples: a blob was created, a button was clicked, a sensor reading changed

### Key Distinction for the Exam
- **Message**: the sender expects the receiver to act on the data; there is a contract
- **Event**: the sender has no expectation; it simply announces something happened

---

## Azure Service Bus

Azure Service Bus is a fully managed enterprise **message broker** with message queues and publish-subscribe topics. It supports advanced features like transactions, sessions, and dead-lettering.

### Service Bus Tiers

| Feature | Basic | Standard | Premium |
|---------|-------|----------|---------|
| Queues | Yes | Yes | Yes |
| Topics/Subscriptions | No | Yes | Yes |
| Sessions | No | Yes | Yes |
| Duplicate detection | No | Yes | Yes |
| Transactions | No | Yes | Yes |
| Message size | 256 KB | 256 KB | 100 MB |
| Max namespace size | N/A | N/A | Up to 80 GB |
| Dedicated resources | No | No | Yes |
| Availability zones | No | No | Yes |
| VNet integration | No | No | Yes |
| Price model | Per operation | Per operation | Per messaging unit |

**Exam tip**: Basic tier does NOT support topics, sessions, duplicate detection, or transactions. If the question mentions any of these features, the answer requires at least Standard tier.

### Service Bus Queues

Service Bus queues provide **point-to-point** communication. Messages are delivered to a single receiver.

#### FIFO (First-In, First-Out)
- Service Bus queues guarantee **ordering within a session**
- Without sessions, ordering is best-effort (messages may arrive out of order due to concurrent receivers)
- To guarantee strict FIFO, use **sessions** with a single session ID

#### Duplicate Detection
- Enabled at queue creation time (cannot be changed later)
- Based on the **MessageId** property
- Configurable **duplicate detection history** time window (default 10 minutes, max 7 days)
- Service Bus discards messages with duplicate MessageId values within the window

#### Dead-Lettering
- Messages that cannot be processed are moved to a **dead-letter queue (DLQ)**
- Every queue/subscription has its own DLQ
- Dead-letter reasons:
  - **MaxDeliveryCount exceeded**: message was received and abandoned too many times (default: 10)
  - **TTL expiration**: message TimeToLive expired (if dead-lettering on expiration is enabled)
  - **Filter evaluation exception**: subscription filter throws an error
  - **Explicit dead-lettering**: application calls `DeadLetterAsync()` on the message
- DLQ path: `<queue-name>/$deadletterqueue`
- Dead-lettered messages retain all properties plus `DeadLetterReason` and `DeadLetterErrorDescription`

#### Sessions
- Enable **ordered, grouped message processing**
- Each message has a **SessionId** property
- Only one receiver can hold a lock on a session at a time (exclusive access)
- Use cases: ordered processing, multiplexed workflows, state management
- Session state can be stored/retrieved (up to the message size limit)
- Must be enabled at queue creation (cannot be changed later)

#### Message Deferral
- Receiver can **defer** a message instead of completing or abandoning it
- Deferred messages remain in the queue but can only be retrieved by **sequence number**
- Use case: processing messages out of order (e.g., waiting for a prerequisite message)

### Topics and Subscriptions

Topics implement the **publish-subscribe** pattern:
- A **topic** receives messages from senders (like a queue)
- A topic has one or more **subscriptions**, each acting as a virtual queue
- Each subscription receives a **copy** of each message sent to the topic
- Multiple subscribers can process messages independently

#### Subscription Filters

Three types of filters:

1. **SQL Filter** (SqlRuleFilter)
   - SQL-like condition expression evaluated against message properties
   - Example: `sys.Label = 'urgent' AND Priority > 3`
   - Supports: `=`, `<>`, `>`, `<`, `>=`, `<=`, `LIKE`, `IN`, `AND`, `OR`, `NOT`, `IS NULL`, `IS NOT NULL`
   - Can reference system properties (prefixed with `sys.`) and user/custom properties

2. **Boolean Filter** (TrueFilter / FalseFilter)
   - `TrueFilter`: subscription receives ALL messages (default for new subscriptions)
   - `FalseFilter`: subscription receives NO messages

3. **Correlation Filter** (CorrelationRuleFilter)
   - Matches against one or more message properties
   - More efficient than SQL filters (hash-based matching)
   - Properties: CorrelationId, MessageId, To, ReplyTo, Label (Subject), SessionId, ReplyToSessionId, ContentType
   - Can also match custom properties
   - Preferred when only equality checks are needed

#### Filter Actions
- Rules can include an **action** that modifies message properties
- Uses SQL-like SET expressions
- Example: `SET Priority = 'High'`
- Actions execute only when the filter matches

### Advanced Features

#### Auto-Forwarding
- Automatically forwards messages from one queue/subscription to another queue or topic
- Enables chaining and fan-out patterns
- Source and destination must be in the **same namespace**

#### Auto-Delete on Idle
- Automatically deletes a queue/topic after a specified idle period
- Minimum: 5 minutes
- Useful for temporary queues (e.g., request-reply patterns)

#### Scheduled Messages
- Send a message now but make it available for retrieval at a specified future time
- Set `ScheduledEnqueueTimeUtc` property
- Or use `ScheduleMessageAsync()` which returns a sequence number for cancellation
- Cancel with `CancelScheduledMessageAsync(sequenceNumber)`

#### Message Batching
- `ServiceBusSender.CreateMessageBatchAsync()` to create a batch
- Add messages with `TryAddMessage()` (returns false if batch is full)
- Send the batch atomically with `SendMessagesAsync(batch)`
- All messages in a batch go to the same queue/topic

#### Transactions
- Group operations into an atomic unit using `ServiceBusClient.CreateTransactionScope()`
- Use `TransactionScope` from `System.Transactions`
- Operations: send, complete, dead-letter, defer, abandon
- All operations succeed or all fail
- Requires Standard or Premium tier

### Message Properties

#### System Properties
| Property | Description |
|----------|-------------|
| `MessageId` | Unique identifier; used for duplicate detection |
| `SessionId` | Session identifier for ordered/grouped processing |
| `PartitionKey` | Routes message to a specific partition (same as SessionId if sessions enabled) |
| `TimeToLive` | How long a message lives before expiring (default: queue-level TTL) |
| `ScheduledEnqueueTimeUtc` | When the message becomes available for retrieval |
| `ContentType` | Content type descriptor (e.g., `application/json`) |
| `CorrelationId` | Used for correlation, often for request-reply |
| `To` | Destination address (routing hint, not used by Service Bus) |
| `ReplyTo` | Where replies should be sent |
| `ReplyToSessionId` | Session ID for the reply queue |
| `Subject` (Label) | Application-defined label |
| `EnqueuedTimeUtc` | When the message was enqueued (read-only) |
| `SequenceNumber` | Unique 64-bit integer assigned by Service Bus (read-only) |
| `DeliveryCount` | Number of times the message has been delivered (read-only) |

#### Custom (Application) Properties
- Key-value pairs added by the application
- Accessed via `ApplicationProperties` dictionary on `ServiceBusMessage`
- Used for routing (subscription filters) and application logic

### Receive Modes

#### ReceiveAndDelete
- Message is **immediately removed** from the queue when delivered to the receiver
- Simplest model, highest throughput
- **Risk**: if the receiver crashes after receiving but before processing, the message is **lost**
- Use when: message loss is acceptable, or processing is idempotent and fast

#### PeekLock (default)
- Two-stage receive:
  1. Message is **locked** (invisible to other receivers) for a lock duration (default: 30 seconds, max: 5 minutes)
  2. Receiver processes the message and then:
     - `CompleteAsync()` - removes the message from the queue
     - `AbandonAsync()` - releases the lock, message becomes available again (increments DeliveryCount)
     - `DeadLetterAsync()` - moves the message to the dead-letter queue
     - `DeferAsync()` - defers the message (retrievable only by sequence number)
     - `RenewMessageLockAsync()` - extends the lock duration
- If the lock expires without any action, the message becomes available again
- **Preferred for most scenarios** as it prevents message loss

### SDK Classes

**Namespace**: `Azure.Messaging.ServiceBus`

| Class | Purpose |
|-------|---------|
| `ServiceBusClient` | Entry point; creates senders, receivers, processors |
| `ServiceBusSender` | Sends messages to a queue or topic |
| `ServiceBusReceiver` | Receives messages from a queue or subscription |
| `ServiceBusProcessor` | Event-driven message processing with automatic message pump |
| `ServiceBusSessionReceiver` | Receives messages for a specific session |
| `ServiceBusSessionProcessor` | Event-driven session-aware message processing |
| `ServiceBusMessage` | Represents a message to send |
| `ServiceBusReceivedMessage` | Represents a received message |
| `ServiceBusMessageBatch` | Batch of messages for efficient sending |

#### Key Patterns

```
// Client creation
ServiceBusClient client = new ServiceBusClient(connectionString);

// Sender
ServiceBusSender sender = client.CreateSender("queue-name");

// Receiver
ServiceBusReceiver receiver = client.CreateReceiver("queue-name");

// Processor (event-driven)
ServiceBusProcessor processor = client.CreateProcessor("queue-name");
processor.ProcessMessageAsync += messageHandler;
processor.ProcessErrorAsync += errorHandler;
await processor.StartProcessingAsync();
```

### Dead-Letter Queue (DLQ)

- Path: `<entity>/$deadletterqueue` (e.g., `myqueue/$deadletterqueue`)
- For subscriptions: `<topic>/subscriptions/<sub>/$deadletterqueue`
- Messages in DLQ have additional properties:
  - `DeadLetterReason`
  - `DeadLetterErrorDescription`
  - `DeadLetterSource` (the original entity)
- DLQ messages do NOT expire (no TTL)
- MaxDeliveryCount: configurable per queue/subscription (default: 10)
- To receive from DLQ, use `ServiceBusReceiver` with `SubQueue = SubQueue.DeadLetter` option
- Alternatively, use the full DLQ path as the entity name

---

## Azure Queue Storage

Azure Queue Storage is a simple, cost-effective message queuing service built on Azure Storage infrastructure.

### Core Concepts

- **Storage account**: provides the namespace (e.g., `https://<account>.queue.core.windows.net`)
- **Queue**: named container for messages within a storage account
- **Message**: up to **64 KB** in size; if using Base64 encoding, the effective payload is ~48 KB
- Queue names: lowercase, 3-63 characters, alphanumeric and hyphens

### Key Characteristics

| Property | Details |
|----------|---------|
| Max message size | 64 KB |
| Max TTL | 7 days (default), or -1 for no expiration |
| Max number of messages | Unlimited (up to storage account capacity, 500 TB) |
| Encoding | Messages are Base64-encoded by default when using the .NET SDK |
| Guaranteed delivery | At-least-once |
| Ordering | Best-effort FIFO (not guaranteed) |
| Transaction support | No |
| Duplicate detection | No |

### SDK Classes

**Namespace**: `Azure.Storage.Queues`

| Class | Purpose |
|-------|---------|
| `QueueServiceClient` | Manages queue service (list queues, create/delete queues) |
| `QueueClient` | Interacts with a specific queue (send, receive, peek, delete) |
| `QueueMessage` | Represents a received message |
| `SendReceipt` | Returned after sending; contains MessageId and PopReceipt |

### Visibility Timeout

- When a message is dequeued (received), it becomes **invisible** to other consumers for the **visibility timeout** period
- Default: **30 seconds**
- Configurable per dequeue operation (max: 7 days)
- If the consumer does not delete the message before the timeout expires, it becomes visible again
- Similar concept to PeekLock in Service Bus, but without explicit Complete/Abandon

### Message TTL (Time-to-Live)

- Default: **7 days**
- Can be set to `-1` (TimeSpan.FromSeconds(-1)) for messages that never expire
- Can be set per message when sending

### Dequeue Count

- Each time a message is dequeued (received), the `DequeueCount` increments
- Used for **poison message handling**: if DequeueCount exceeds a threshold, move the message to a poison queue
- No automatic dead-lettering (must implement manually)

### Poison Message Handling

Queue Storage does NOT have built-in dead-lettering. To handle poison messages:

1. Check `DequeueCount` on each received message
2. If count exceeds a threshold (e.g., 5):
   - Move the message to a separate "poison" queue (e.g., `myqueue-poison`)
   - Delete the message from the original queue
3. Process poison messages separately (alert, log, manual intervention)

---

## Service Bus vs Queue Storage: When to Use Which

### Choose Azure Service Bus When You Need:
- Message size > 64 KB (up to 256 KB Standard, 100 MB Premium)
- Guaranteed FIFO with sessions
- Duplicate detection
- Topics and subscriptions (pub-sub)
- Transactions
- Role-based access control (RBAC) at message level
- Dead-letter queue (built-in)
- Message deferral
- Message sessions (grouped, ordered processing)
- Scheduled delivery
- Long-polling receive (> 7 days TTL)
- Messages that must NOT expire

### Choose Azure Queue Storage When You Need:
- Simple, cost-effective queuing
- Queue size > 80 GB (up to 500 TB per storage account)
- Audit trail of all messages (all messages logged)
- Server-side transaction logs
- Progress tracking via visibility timeout and dequeue count
- Integration with other Azure Storage services (Blobs, Tables)
- Messages that are relatively simple and do not need advanced routing
- Cost is a primary concern (Queue Storage is significantly cheaper)

### Decision Quick Reference

| Criteria | Service Bus | Queue Storage |
|----------|-------------|---------------|
| Max message size | 256 KB / 100 MB | 64 KB |
| Max queue size | 1-80 GB | 500 TB |
| Message TTL | Configurable / infinite | 7 days / infinite |
| Delivery guarantee | At-most-once, At-least-once | At-least-once |
| FIFO guarantee | Yes (with sessions) | No (best-effort) |
| Transactions | Yes | No |
| Pub-sub (topics) | Yes | No |
| Dead-lettering | Built-in | Manual |
| Duplicate detection | Yes | No |
| Cost | Higher | Lower |
| Receive model | Push (processor) + Pull | Pull only |

---

## Dead-Letter Queue Patterns (AI-200 Addition)

### Dead-Letter Queue (DLQ) Architecture

Every Service Bus queue and subscription has an associated dead-letter sub-queue. Dead-lettered messages are stored separately and can be inspected, reprocessed, or discarded.

```
Main Queue/Subscription
  |
  +-- Messages flow in
  |
  +-- Processing failure / TTL expiration / filter exception
  |
  +-- Dead-Letter Sub-Queue ($deadletterqueue)
        |
        +-- DeadLetterReason property
        +-- DeadLetterErrorDescription property
        +-- Original message properties preserved
```

### Dead-Letter Reasons

| Reason | Trigger | Configuration |
|--------|---------|--------------|
| **MaxDeliveryCountExceeded** | Message abandoned/unlocked more than MaxDeliveryCount times | Queue property: `MaxDeliveryCount` (default: 10) |
| **TTLExpiredException** | Message TimeToLive expired | Queue property: `EnableDeadLetteringOnMessageExpiration` must be `true` |
| **HeaderSizeExceeded** | Message headers exceed 64 KB limit | N/A --- automatic |
| **FilterEvaluationException** | Subscription filter throws an error evaluating the message | N/A --- automatic for topic subscriptions |
| **Application dead-lettering** | Code explicitly calls `DeadLetterAsync()` with custom reason | Application code decision |

**Exam tip:** Dead-lettering on TTL expiration is **not enabled by default**. You must set `EnableDeadLetteringOnMessageExpiration = true` on the queue or subscription. Without this, expired messages are simply discarded.

### DLQ Message Properties

Dead-lettered messages retain all original properties plus:

| Property | Description |
|----------|-------------|
| `DeadLetterReason` | Why the message was dead-lettered (e.g., "MaxDeliveryCountExceeded") |
| `DeadLetterErrorDescription` | Additional error details |
| `DeadLetterSource` | The original entity path (e.g., "myqueue" or "mytopic/subscriptions/mysub") |
| `EnqueuedTimeUtc` | Original enqueue time (preserved) |
| `SequenceNumber` | Original sequence number (preserved) |

### DLQ Paths

| Entity | DLQ Path |
|--------|----------|
| Queue | `<queue-name>/$deadletterqueue` |
| Subscription | `<topic-name>/subscriptions/<subscription-name>/$deadletterqueue` |

### ForwardDeadLetteredMessagesTo

Automatically forward dead-lettered messages from one entity to another queue or topic:

```csharp
// Set up auto-forwarding of dead-lettered messages to a central DLQ processing queue
var options = new CreateQueueOptions("order-queue")
{
    ForwardDeadLetteredMessagesTo = "dlq-processing-queue",
    MaxDeliveryCount = 5
};
```

**Key constraints:**
- Source and destination must be in the **same namespace**
- The destination entity must exist before configuring forwarding
- Creates a centralized dead-letter processing pattern --- all DLQ messages from multiple queues flow to one processing queue

### Inspecting Dead-Letter Messages

```csharp
// Create a receiver for the dead-letter sub-queue
var client = new ServiceBusClient(connectionString);
var dlqReceiver = client.CreateReceiver("order-queue",
    new ServiceBusReceiverOptions { SubQueue = SubQueue.DeadLetter });

// Peek at dead-letter messages without removing them
var peekedMessages = await dlqReceiver.PeekMessagesAsync(maxMessages: 10);

foreach (var msg in peekedMessages)
{
    Console.WriteLine($"MessageId: {msg.MessageId}");
    Console.WriteLine($"DeadLetterReason: {msg.DeadLetterReason}");
    Console.WriteLine($"DeadLetterErrorDescription: {msg.DeadLetterErrorDescription}");
    Console.WriteLine($"DeadLetterSource: {msg.DeadLetterSource}");
    Console.WriteLine($"Original EnqueuedTime: {msg.EnqueuedTime}");
    Console.WriteLine($"Body: {msg.Body}");
    Console.WriteLine("---");
}
```

### Reprocessing Dead-Letter Messages

Pattern: Read from DLQ, fix the issue, re-send to the original queue.

```csharp
var dlqReceiver = client.CreateReceiver("order-queue",
    new ServiceBusReceiverOptions { SubQueue = SubQueue.DeadLetter });
var sender = client.CreateSender("order-queue");

// Receive and reprocess dead-lettered messages
var dlqMessage = await dlqReceiver.ReceiveMessageAsync(TimeSpan.FromSeconds(5));
if (dlqMessage != null)
{
    // Create a new message with the original body (cannot re-send the received message directly)
    var reprocessedMessage = new ServiceBusMessage(dlqMessage.Body)
    {
        MessageId = dlqMessage.MessageId,
        ContentType = dlqMessage.ContentType,
        Subject = dlqMessage.Subject,
        CorrelationId = dlqMessage.CorrelationId
    };

    // Copy application properties
    foreach (var prop in dlqMessage.ApplicationProperties)
    {
        reprocessedMessage.ApplicationProperties.Add(prop.Key, prop.Value);
    }

    // Re-send to the original queue
    await sender.SendMessageAsync(reprocessedMessage);

    // Complete the DLQ message (removes it from the DLQ)
    await dlqReceiver.CompleteAsync(dlqMessage);

    Console.WriteLine($"Reprocessed message {dlqMessage.MessageId}");
}
```

### Poison Message Handling Strategy

1. **Set appropriate MaxDeliveryCount** --- balance between retry tolerance and fast failure detection (default: 10, common production: 3-5)
2. **Enable dead-lettering on TTL expiration** for queues with time-sensitive messages
3. **Use ForwardDeadLetteredMessagesTo** to centralize DLQ processing across multiple queues
4. **Monitor DLQ depth** with Azure Monitor metrics (`DeadletteredMessages` metric)
5. **Alert on DLQ messages** --- create a metric alert when `DeadletteredMessages > 0`
6. **Implement a DLQ processor** --- a background service or Azure Function that inspects, logs, and either reprocesses or archives dead-lettered messages

### Monitoring Dead-Letter Queues

```bash
# Check dead-letter message count via CLI
az servicebus queue show --resource-group myRG \
  --namespace-name mySBNamespace --name order-queue \
  --query "countDetails.deadLetterMessageCount"

# Monitor with Azure Monitor metric
# Metric: DeadletteredMessages (on the queue entity)
# Aggregation: Total
# Alert threshold: > 0
```
