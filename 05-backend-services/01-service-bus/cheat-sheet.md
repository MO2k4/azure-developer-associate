# Cheat Sheet - Develop Message-Based Solutions

## Service Bus vs Queue Storage Comparison

| Feature | Azure Service Bus | Azure Queue Storage |
|---------|-------------------|---------------------|
| **Protocol** | AMQP 1.0, HTTP/REST | HTTP/REST |
| **Max message size** | 256 KB (Standard), 100 MB (Premium) | 64 KB |
| **Max queue size** | 1 GB - 80 GB | 500 TB |
| **Message TTL** | Configurable, can be infinite | Default 7 days, can be infinite (-1) |
| **Ordering** | FIFO guaranteed (with sessions) | Best-effort FIFO (not guaranteed) |
| **Delivery guarantee** | At-least-once, At-most-once | At-least-once |
| **Duplicate detection** | Yes (Standard+) | No |
| **Transactions** | Yes (Standard+) | No |
| **Topics (pub-sub)** | Yes (Standard+) | No |
| **Sessions** | Yes (Standard+) | No |
| **Dead-letter queue** | Built-in, automatic | Manual implementation required |
| **Scheduled delivery** | Yes | Yes (via visibility timeout) |
| **Batch receive** | Yes | Yes (up to 32 messages) |
| **Receive model** | Push (Processor) + Pull | Pull only |
| **Message locking** | PeekLock with explicit Complete/Abandon | Visibility timeout |
| **Max message count** | Unlimited (within queue size) | Unlimited (within 500 TB) |
| **Cost** | Higher (per operation or messaging unit) | Lower (storage + transactions) |
| **Server-side logs** | No | Yes (Storage Analytics) |
| **Role-based access** | Shared Access Policies, RBAC | Storage account keys, SAS, RBAC |

---

## Service Bus Tier Comparison

| Feature | Basic | Standard | Premium |
|---------|-------|----------|---------|
| **Queues** | Yes | Yes | Yes |
| **Topics/Subscriptions** | No | Yes | Yes |
| **Sessions** | No | Yes | Yes |
| **Duplicate detection** | No | Yes | Yes |
| **Transactions** | No | Yes | Yes |
| **Dead-letter queue** | Yes | Yes | Yes |
| **Scheduled messages** | Yes | Yes | Yes |
| **Auto-forwarding** | No | Yes | Yes |
| **Message size** | 256 KB | 256 KB | 100 MB |
| **Dedicated resources** | No | No | Yes |
| **VNet/Private endpoint** | No | No | Yes |
| **Availability zones** | No | No | Yes |
| **Geo-disaster recovery** | No | Yes | Yes |
| **Pricing model** | Per operation | Per operation | Per messaging unit (MU) |

**Key takeaway**: If the question mentions topics, sessions, duplicate detection, or transactions, you need at least **Standard** tier. If it mentions VNet, dedicated resources, or messages > 256 KB, you need **Premium**.

---

## Receive Mode Comparison

| Aspect | PeekLock (Default) | ReceiveAndDelete |
|--------|-------------------|------------------|
| **Delivery guarantee** | At-least-once | At-most-once |
| **Message removal** | After explicit `Complete()` | Immediately on delivery |
| **On failure** | Message reappears (Abandon/lock expiry) | Message is LOST |
| **Lock duration** | Default 30s, max 5min, renewable | N/A |
| **DeliveryCount** | Incremented on each delivery | Always 1 |
| **Settlement actions** | Complete, Abandon, DeadLetter, Defer | None needed |
| **Throughput** | Lower (two-phase) | Higher (single-phase) |
| **Use when** | Data loss is unacceptable | Speed matters, loss is acceptable |

---

## SDK Class Hierarchy

### Azure.Messaging.ServiceBus

```
ServiceBusClient (connection string or TokenCredential)
  |
  +-- CreateSender(queueOrTopic)          --> ServiceBusSender
  |     |-- SendMessageAsync(message)
  |     |-- SendMessagesAsync(batch)
  |     |-- CreateMessageBatchAsync()      --> ServiceBusMessageBatch
  |     |-- ScheduleMessageAsync(msg, time)
  |     |-- CancelScheduledMessageAsync(seq)
  |
  +-- CreateReceiver(queue [, options])    --> ServiceBusReceiver
  |     |-- ReceiveMessageAsync(timeout)
  |     |-- ReceiveMessagesAsync(max, timeout)
  |     |-- CompleteMessageAsync(msg)
  |     |-- AbandonMessageAsync(msg)
  |     |-- DeadLetterMessageAsync(msg)
  |     |-- DeferMessageAsync(msg)
  |     |-- RenewMessageLockAsync(msg)
  |     |-- PeekMessageAsync()
  |
  +-- CreateProcessor(queue [, options])   --> ServiceBusProcessor
  |     |-- ProcessMessageAsync event
  |     |-- ProcessErrorAsync event
  |     |-- StartProcessingAsync()
  |     |-- StopProcessingAsync()
  |
  +-- AcceptSessionAsync(queue, sessionId) --> ServiceBusSessionReceiver
  +-- AcceptNextSessionAsync(queue)        --> ServiceBusSessionReceiver
  |     |-- SessionId property
  |     |-- GetSessionStateAsync()
  |     |-- SetSessionStateAsync(state)
  |     |-- (same receive methods as ServiceBusReceiver)
  |
  +-- CreateSessionProcessor(queue)        --> ServiceBusSessionProcessor
        |-- ProcessMessageAsync event
        |-- ProcessErrorAsync event
```

### Azure.Storage.Queues

```
QueueServiceClient (connection string or TokenCredential)
  |-- GetQueueClient(queueName)            --> QueueClient
  |-- GetQueuesAsync()

QueueClient (connection string, queueName)
  |-- CreateIfNotExistsAsync()
  |-- DeleteIfExistsAsync()
  |-- SendMessageAsync(text [, visibility, ttl])  --> SendReceipt
  |-- ReceiveMessageAsync([visibility])            --> QueueMessage
  |-- ReceiveMessagesAsync([max, visibility])      --> QueueMessage[]
  |-- PeekMessageAsync()                           --> PeekedMessage
  |-- PeekMessagesAsync([max])                     --> PeekedMessage[]
  |-- UpdateMessageAsync(id, popReceipt, text, visibility) --> UpdateReceipt
  |-- DeleteMessageAsync(id, popReceipt)
  |-- ClearMessagesAsync()
  |-- GetPropertiesAsync()                         --> QueueProperties
```

---

## Common Service Bus Message Properties

### System Properties (Set by SDK/Service)

| Property | Type | Description | Exam Relevance |
|----------|------|-------------|----------------|
| `MessageId` | string | Unique ID, used for duplicate detection | High |
| `SessionId` | string | Groups messages for ordered processing | High |
| `PartitionKey` | string | Routing to partition (= SessionId if sessions on) | Medium |
| `TimeToLive` | TimeSpan | Message expiration duration | High |
| `ScheduledEnqueueTimeUtc` | DateTimeOffset | Scheduled delivery time | High |
| `SequenceNumber` | long | Unique broker-assigned sequence (read-only) | Medium |
| `DeliveryCount` | int | Number of delivery attempts (read-only) | High |
| `EnqueuedTime` | DateTimeOffset | When the message was enqueued (read-only) | Low |
| `ContentType` | string | e.g., "application/json" | Medium |
| `CorrelationId` | string | For correlation/request-reply | Medium |
| `Subject` (Label) | string | Application-defined label | Medium |
| `To` | string | Destination hint (not used by broker) | Low |
| `ReplyTo` | string | Reply destination | Low |
| `ReplyToSessionId` | string | Session for reply | Low |

### Custom Properties
- Stored in `ApplicationProperties` dictionary
- Key-value pairs (string key, object value)
- Used in subscription filters (SQL and Correlation)

---

## Queue Storage Key Numbers

| Limit | Value |
|-------|-------|
| Max message size | 64 KB |
| Effective payload (Base64) | ~48 KB |
| Max messages per dequeue | 32 |
| Default visibility timeout | 30 seconds |
| Max visibility timeout | 7 days |
| Default TTL | 7 days |
| Max queue size | 500 TB (storage account limit) |
| Queue name length | 3-63 characters, lowercase |

---

## Subscription Filter Types

| Filter Type | Matching | Performance | Use When |
|-------------|----------|-------------|----------|
| **SQL Filter** | SQL-like expressions, supports `>`, `<`, `LIKE`, `IN`, `AND`, `OR` | Slower (expression eval) | Complex conditions, ranges, LIKE patterns |
| **Correlation Filter** | Exact equality on properties | Fastest (hash-based) | Simple equality checks only |
| **Boolean Filter** | True or False | N/A | TrueFilter = receive all; FalseFilter = receive none |

**Default rule**: New subscriptions have a `$Default` rule with `TrueFilter` (receives all messages). You must **delete** this rule before custom filters take effect properly (rules are OR-ed).

---

## Exam Gotchas

1. **Basic tier does NOT support topics**. If a question mentions topics/subscriptions, the answer MUST use Standard or Premium tier.

2. **Sessions must be enabled at queue/subscription creation time**. They cannot be toggled on/off after creation.

3. **Duplicate detection must be enabled at creation time**. Cannot be added to an existing queue.

4. **Default subscription rule is TrueFilter**. Adding a new filter rule does NOT remove the default. You must explicitly delete `$Default` -- otherwise the subscription still receives ALL messages.

5. **Queue Storage messages are Base64-encoded by default** in the .NET SDK. A 50 KB payload exceeds the 64 KB limit after encoding (~67 KB). Use the claim-check pattern (store in Blob, send reference).

6. **PeekLock is the DEFAULT** receive mode for Service Bus. ReceiveAndDelete must be explicitly configured.

7. **Queue Storage has NO built-in dead-letter queue**. You must implement poison message handling manually using `DequeueCount`.

8. **MaxDeliveryCount** default is 10 for Service Bus. When exceeded, the message is automatically moved to the DLQ.

9. **Dead-letter queue messages do NOT expire**. They stay in the DLQ until explicitly processed or the entity is deleted.

10. **ServiceBusProcessor requires BOTH handlers**: `ProcessMessageAsync` AND `ProcessErrorAsync`. Failing to register the error handler causes a runtime exception.

11. **Deferred messages** can ONLY be retrieved by their sequence number. They cannot be received through normal receive operations.

12. **ScheduleMessageAsync** returns a sequence number that can be used with `CancelScheduledMessageAsync` to cancel the scheduled message. Setting `ScheduledEnqueueTimeUtc` on the message directly does not return a sequence number.

13. **Service Bus Premium** is required for messages larger than 256 KB (up to 100 MB) and for VNet integration.

14. **Correlation filters are more efficient** than SQL filters. Prefer them when you only need equality matching.

15. **Queue Storage visibility timeout** is NOT the same as Service Bus PeekLock. With Queue Storage, there is no explicit Complete/Abandon -- you must delete the message before the timeout expires, or it becomes visible again.

16. **Auto-forwarding** source and destination must be in the **same Service Bus namespace**.

17. **Service Bus sessions** provide session state storage (Get/Set) that persists across receivers -- useful for maintaining workflow state.

18. **Multiple rules on a subscription are OR-ed**. A message is delivered if ANY rule matches.

---

## Dead-Letter Queue --- Quick Reference

### CLI Commands

```bash
# Check dead-letter count on a queue
az servicebus queue show --resource-group myRG \
  --namespace-name myNS --name myqueue \
  --query "countDetails.deadLetterMessageCount"

# Check dead-letter count on a subscription
az servicebus topic subscription show --resource-group myRG \
  --namespace-name myNS --topic-name mytopic --name mysub \
  --query "countDetails.deadLetterMessageCount"

# Create a queue with dead-letter on expiration and custom MaxDeliveryCount
az servicebus queue create --resource-group myRG \
  --namespace-name myNS --name myqueue \
  --dead-letter-on-filter-exceptions true \
  --enable-dead-lettering-on-message-expiration true \
  --max-delivery-count 5

# Create a queue with ForwardDeadLetteredMessagesTo
az servicebus queue create --resource-group myRG \
  --namespace-name myNS --name myqueue \
  --forward-dead-lettered-messages-to dlq-processor-queue
```

### DLQ Paths

| Entity | DLQ Path |
|--------|----------|
| Queue | `<queue>/$deadletterqueue` |
| Subscription | `<topic>/subscriptions/<sub>/$deadletterqueue` |

### DLQ Properties on Dead-Lettered Messages

| Property | Description |
|----------|-------------|
| `DeadLetterReason` | Reason string (e.g., "MaxDeliveryCountExceeded") |
| `DeadLetterErrorDescription` | Error details |
| `DeadLetterSource` | Original queue/subscription path |

### DLQ Gotchas

1. **DLQ messages do NOT expire** --- they stay until explicitly consumed or the namespace is deleted.
2. **Dead-lettering on TTL expiration must be enabled explicitly** --- `EnableDeadLetteringOnMessageExpiration = true`.
3. **ForwardDeadLetteredMessagesTo** requires source and destination in the **same namespace**.
4. **MaxDeliveryCount default is 10** --- consider lowering to 3-5 for faster failure detection.
5. **You cannot re-send a received DLQ message directly** --- create a new `ServiceBusMessage` from the body and properties.
