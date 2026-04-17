# Practice Questions - Develop Message-Based Solutions

---

## Question 1

Your application needs to process messages in strict FIFO order. Multiple consumers will read from the same queue. Which Azure Service Bus feature should you enable?

A. Duplicate detection
B. Partitioning
C. Sessions
D. Dead-lettering

<details>
<summary>Show Answer</summary>

**Answer: C. Sessions**

Sessions guarantee ordered processing of related messages. When sessions are enabled, each session is locked to a single receiver at a time, ensuring that messages within a session are processed in FIFO order. Without sessions, Service Bus provides best-effort ordering but cannot guarantee it with multiple concurrent consumers. Duplicate detection (A) prevents duplicate messages but does not guarantee ordering. Partitioning (B) distributes messages across multiple message brokers and can reduce ordering guarantees. Dead-lettering (D) handles failed messages.

</details>

---

## Question 2

You are designing a solution where a single message sent to a Service Bus entity must be received by multiple independent consumers. Which Service Bus entity should you use?

A. Queue
B. Topic with subscriptions
C. Queue with sessions
D. Queue with auto-forwarding

<details>
<summary>Show Answer</summary>

**Answer: B. Topic with subscriptions**

Topics implement the publish-subscribe pattern. When a message is sent to a topic, each subscription receives a copy of the message. This allows multiple independent consumers to process the same message. Queues (A, C) deliver each message to only one consumer (competing consumers pattern). Auto-forwarding (D) forwards messages from one entity to another but does not duplicate them to multiple consumers.

</details>

---

## Question 3

A message in a Service Bus queue has been received and abandoned 10 times (the default MaxDeliveryCount). What happens to the message on the next delivery attempt?

A. The message is deleted permanently
B. The message is moved to the dead-letter queue
C. The message remains in the queue and is delivered again
D. The message's TimeToLive is reset

<details>
<summary>Show Answer</summary>

**Answer: B. The message is moved to the dead-letter queue**

When a message's DeliveryCount exceeds the MaxDeliveryCount (default: 10), Service Bus automatically moves the message to the dead-letter queue (DLQ) associated with that queue. The message is not deleted (A) or kept in the main queue (C). The DLQ allows you to inspect and reprocess failed messages. The TTL is not affected (D).

</details>

---

## Question 4

You are using the `ServiceBusReceiver` with `PeekLock` mode. After receiving a message, your processing logic encounters a transient error. You want the message to be available for another processing attempt immediately. Which method should you call?

A. `CompleteMessageAsync()`
B. `AbandonMessageAsync()`
C. `DeadLetterMessageAsync()`
D. `DeferMessageAsync()`

<details>
<summary>Show Answer</summary>

**Answer: B. AbandonMessageAsync()**

`AbandonMessageAsync()` releases the lock on the message, making it immediately available for another receiver (or the same receiver) to pick up. The DeliveryCount is incremented. `CompleteMessageAsync()` (A) would remove the message from the queue permanently. `DeadLetterMessageAsync()` (C) would move the message to the DLQ, preventing normal reprocessing. `DeferMessageAsync()` (D) would defer the message, making it retrievable only by its sequence number.

</details>

---

## Question 5

Your application needs to send messages to Azure Queue Storage. The message payload is a 50 KB JSON document. What is the most appropriate approach?

A. Send the message directly; Queue Storage supports messages up to 64 KB
B. Store the JSON in Blob Storage and send a reference in the queue message
C. Compress the JSON before sending
D. Split the message into multiple smaller messages

<details>
<summary>Show Answer</summary>

**Answer: B. Store the JSON in Blob Storage and send a reference in the queue message**

While Queue Storage technically supports messages up to 64 KB, the .NET SDK uses Base64 encoding by default, which increases the size by approximately 33%. A 50 KB payload would become approximately 67 KB after encoding, exceeding the 64 KB limit. The recommended pattern for larger payloads is to store the data in Blob Storage and send a reference (blob URI) in the queue message. This is called the "claim check" pattern.

</details>

---

## Question 6

Which Service Bus receive mode provides the highest throughput but risks message loss if the consumer crashes?

A. PeekLock
B. ReceiveAndDelete
C. PeekOnly
D. TransactionalReceive

<details>
<summary>Show Answer</summary>

**Answer: B. ReceiveAndDelete**

In `ReceiveAndDelete` mode, the message is immediately removed from the queue when delivered to the consumer. This provides the highest throughput because there is no need for a second operation (Complete/Abandon). However, if the consumer crashes after receiving the message but before processing it, the message is lost. `PeekLock` (A) is safer because the message remains in the queue until explicitly completed. `PeekOnly` (C) and `TransactionalReceive` (D) are not valid Service Bus receive modes.

</details>

---

## Question 7

You need to create a Service Bus topic subscription that receives only messages where the `Region` custom property equals "US-West" and the `Priority` custom property is greater than 3. Which filter type and expression should you use?

A. Correlation filter with Region = "US-West"
B. SQL filter: `Region = 'US-West' AND Priority > 3`
C. Boolean filter set to True
D. Correlation filter with Region = "US-West" and Priority = 3

<details>
<summary>Show Answer</summary>

**Answer: B. SQL filter: `Region = 'US-West' AND Priority > 3`**

A SQL filter supports complex conditions including comparison operators (`>`, `<`, `>=`, etc.) and logical operators (`AND`, `OR`). The requirement includes a greater-than comparison (`Priority > 3`), which correlation filters do not support -- correlation filters only support equality matching. Option A only filters on Region. Option C would receive all messages. Option D uses a correlation filter which only supports equality (Priority = 3, not Priority > 3).

</details>

---

## Question 8

You want to implement poison message handling for Azure Queue Storage. Which property on the dequeued message helps you identify a poison message?

A. `MessageId`
B. `PopReceipt`
C. `DequeueCount`
D. `ExpiresOn`

<details>
<summary>Show Answer</summary>

**Answer: C. DequeueCount**

The `DequeueCount` property tracks how many times a message has been dequeued (received). Each time a message is received and the visibility timeout expires without the message being deleted, the count increases. If the count exceeds a threshold you define (e.g., 5), you should treat it as a poison message and move it to a separate "poison" queue. `MessageId` (A) identifies the message. `PopReceipt` (B) is needed for delete/update operations. `ExpiresOn` (D) indicates when the message expires.

</details>

---

## Question 9

Your company has a queue that receives 100,000 messages per day. Each message is a small JSON payload (< 1 KB). The processing order does not matter, and no advanced features like sessions or transactions are needed. Cost is the primary concern. Which service should you choose?

A. Azure Service Bus Premium tier
B. Azure Service Bus Standard tier
C. Azure Queue Storage
D. Azure Event Hubs

<details>
<summary>Show Answer</summary>

**Answer: C. Azure Queue Storage**

Azure Queue Storage is the most cost-effective queuing solution. The scenario does not require any advanced features (sessions, transactions, topics, FIFO ordering, duplicate detection) that would necessitate Service Bus. Queue Storage charges based on storage and transaction counts, making it significantly cheaper than Service Bus for simple queuing scenarios. Event Hubs (D) is designed for high-throughput event streaming, not message queuing.

</details>

---

## Question 10

You are using `ServiceBusProcessor` and set `AutoCompleteMessages = true`. What happens after the `ProcessMessageAsync` handler completes without throwing an exception?

A. The message remains in the queue
B. The message is automatically completed (removed from the queue)
C. The message is moved to the dead-letter queue
D. The message lock is renewed

<details>
<summary>Show Answer</summary>

**Answer: B. The message is automatically completed (removed from the queue)**

When `AutoCompleteMessages` is set to `true` (which is the default), the `ServiceBusProcessor` automatically calls `CompleteMessageAsync()` after the message handler finishes successfully. If the handler throws an exception, the message is automatically abandoned (not completed), and it becomes available for redelivery. Setting it to `false` requires you to manually call `CompleteMessageAsync()` within the handler.

</details>

---

## Question 11

You need to send a message to a Service Bus queue that should only become available for processing at 3:00 PM UTC tomorrow. Which approach should you use?

A. Set the `TimeToLive` property to the time remaining until 3:00 PM UTC
B. Set the `ScheduledEnqueueTimeUtc` property to tomorrow at 3:00 PM UTC
C. Use a Timer Trigger Azure Function to send the message at 3:00 PM UTC
D. Set the `VisibilityTimeout` to the time remaining until 3:00 PM UTC

<details>
<summary>Show Answer</summary>

**Answer: B. Set the `ScheduledEnqueueTimeUtc` property to tomorrow at 3:00 PM UTC**

The `ScheduledEnqueueTimeUtc` property is specifically designed for scheduling messages to become available at a future time. The message is sent immediately to Service Bus but is not visible to receivers until the specified time. `TimeToLive` (A) controls when a message expires, not when it becomes available. Using a Timer Trigger (C) would work but adds unnecessary complexity. `VisibilityTimeout` (D) is an Azure Queue Storage concept, not Service Bus.

</details>

---

## Question 12

Which of the following features is available in Service Bus Standard tier but NOT in Basic tier? (Choose all that apply)

A. Queues
B. Topics and subscriptions
C. Dead-letter queue
D. Sessions
E. Duplicate detection

<details>
<summary>Show Answer</summary>

**Answer: B, D, E**

Service Bus Basic tier supports queues and dead-letter queues but does NOT support topics/subscriptions, sessions, or duplicate detection. These features require at least the Standard tier. Queues (A) and dead-letter queues (C) are available in all tiers, including Basic.

</details>

---

## Question 13

You have a Service Bus topic with a subscription that has the default `$Default` rule (TrueFilter). You add a new SQL filter rule to this subscription. What is the expected behavior?

A. Only messages matching the SQL filter are received
B. All messages are received (both the default rule and SQL filter apply with OR logic)
C. An error occurs because you cannot have multiple rules
D. The SQL filter replaces the default rule

<details>
<summary>Show Answer</summary>

**Answer: B. All messages are received (both the default rule and SQL filter apply with OR logic)**

When you add a new rule to a subscription, the existing `$Default` rule (TrueFilter) is NOT automatically removed. Multiple rules on a subscription are evaluated with OR logic -- if any rule matches, the message is delivered to the subscription. Since TrueFilter matches all messages, the subscription continues to receive all messages regardless of the new SQL filter. To make the SQL filter effective, you must explicitly delete the `$Default` rule.

</details>

---

## Question 14

You are designing a system where order processing messages must be grouped by customer ID and processed in order within each group. Different customer groups can be processed concurrently. Which Service Bus feature and configuration should you use?

A. Create separate queues for each customer
B. Use a single queue with sessions, setting SessionId to the customer ID
C. Use topics with a subscription filter per customer
D. Use duplicate detection with MessageId set to customer ID

<details>
<summary>Show Answer</summary>

**Answer: B. Use a single queue with sessions, setting SessionId to the customer ID**

Service Bus sessions are designed for exactly this scenario. By setting the `SessionId` to the customer ID, all messages for a customer are grouped together and delivered in FIFO order to the session receiver. Different sessions (customers) can be processed concurrently by different receivers, each holding an exclusive lock on their session. Creating separate queues (A) would not scale. Topic filters (C) would route messages but not guarantee ordering. Duplicate detection (D) prevents duplicates but does not provide ordering.

</details>

---

## Question 15

You receive a message from Azure Queue Storage with `DequeueCount = 1`. You process it successfully but your application crashes before calling `DeleteMessageAsync()`. The visibility timeout is set to 60 seconds. What happens?

A. The message is permanently deleted after 60 seconds
B. The message becomes visible again after 60 seconds with DequeueCount = 1
C. The message becomes visible again after 60 seconds with DequeueCount still 1 (increments on next dequeue)
D. The message is moved to a dead-letter queue

<details>
<summary>Show Answer</summary>

**Answer: C. The message becomes visible again after 60 seconds with DequeueCount still 1 (increments on next dequeue)**

When the visibility timeout expires without the message being deleted, the message becomes visible again in the queue. The `DequeueCount` remains at 1 until the message is dequeued again, at which point it increments to 2. The message is NOT deleted (A) -- that requires an explicit `DeleteMessageAsync()` call. Queue Storage does NOT have a built-in dead-letter queue (D) -- poison message handling must be implemented manually. The DequeueCount reflects the number of times the message has been dequeued, and it only increments when the message is actually received again.

</details>

---

## Question (DLQ-1) --- Dead-Letter on Expiration

You have a Service Bus queue with a default message TTL of 5 minutes. Messages that expire should be moved to the dead-letter queue for investigation. After deploying, you discover expired messages are being discarded instead. What is the issue?

- A) The queue tier is Basic, which does not support dead-lettering
- B) EnableDeadLetteringOnMessageExpiration is not set to true
- C) The dead-letter queue has not been created manually
- D) The MaxDeliveryCount is set too high

<details>
<summary>Answer</summary>

**B) EnableDeadLetteringOnMessageExpiration is not set to true**

Dead-lettering on TTL expiration is not enabled by default. You must explicitly set `EnableDeadLetteringOnMessageExpiration = true` on the queue. Without this setting, expired messages are simply discarded. The dead-letter sub-queue is created automatically (no manual creation needed). MaxDeliveryCount affects abandon-based dead-lettering, not TTL-based.

</details>

---

## Question (DLQ-2) --- ForwardDeadLetteredMessagesTo

You want to centralize dead-letter processing by forwarding DLQ messages from multiple queues to a single processing queue. Which constraint applies?

- A) The processing queue must be in a different namespace for isolation
- B) The source queue and destination must be in the same namespace
- C) ForwardDeadLetteredMessagesTo only works with topics, not queues
- D) The feature requires Premium tier

<details>
<summary>Answer</summary>

**B) The source queue and destination must be in the same namespace**

`ForwardDeadLetteredMessagesTo` requires the source and destination entities to be in the same Service Bus namespace. It works with both queues and subscriptions as sources, and queues or topics as destinations. It is available on Standard and Premium tiers.

</details>

---

## Question (DLQ-3) --- DLQ Message Lifetime

A message is moved to the dead-letter queue after exceeding MaxDeliveryCount. How long does the message remain in the dead-letter queue?

- A) It expires after the original message TTL
- B) It expires after the queue's default TTL
- C) It remains indefinitely until explicitly consumed or deleted
- D) It expires after 14 days

<details>
<summary>Answer</summary>

**C) It remains indefinitely until explicitly consumed or deleted**

Messages in the dead-letter queue do not expire. They remain there until an application reads and completes them, or until the namespace is deleted. This is important for monitoring --- unprocessed DLQ messages accumulate and should be actively managed.

</details>
