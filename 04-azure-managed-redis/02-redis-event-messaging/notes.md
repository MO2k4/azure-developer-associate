# Redis Event Messaging - Study Notes

## 1. Messaging Models in Redis

Redis provides two distinct messaging mechanisms: **Pub/Sub** and **Streams**. They serve different use cases and have fundamentally different delivery guarantees.

| Feature | Pub/Sub | Streams |
|---------|---------|---------|
| Persistence | No — messages are fire-and-forget | Yes — messages stored in a log |
| Delivery | At-most-once | At-least-once (with consumer groups) |
| Replay | No — missed messages are lost | Yes — consumers can read from any position |
| Consumer groups | No | Yes — built-in work distribution |
| Backpressure | No — slow subscribers drop messages | Yes — consumers read at their own pace |
| Message ordering | Per-channel, but no guarantees if subscriber is offline | Guaranteed — append-only log with IDs |
| Use case | Real-time notifications, chat, invalidation signals | Event sourcing, task queues, audit logs |

**Exam tip:** If the exam describes a scenario where messages must not be lost or must be processed exactly once, the answer is Streams with consumer groups — never Pub/Sub. Pub/Sub is only correct when message loss is acceptable (cache invalidation, live dashboards).

---

## 2. Redis Pub/Sub

### How Pub/Sub Works

Pub/Sub is a broadcast messaging pattern. Publishers send messages to **channels**. Subscribers listen on channels and receive messages in real time. There is no message storage — if no subscriber is listening when a message is published, it is lost.

```
Publisher  ──PUBLISH──►  Channel  ──deliver──►  Subscriber A
                                  ──deliver──►  Subscriber B
                                  ──deliver──►  Subscriber C
```

### Core Commands

```
SUBSCRIBE channel1 channel2       -- subscribe to specific channels
PSUBSCRIBE pattern*               -- subscribe to channels matching a glob pattern
PUBLISH channel1 "hello"          -- publish a message (returns number of receivers)
UNSUBSCRIBE channel1              -- unsubscribe from a channel
PUNSUBSCRIBE pattern*             -- unsubscribe from a pattern
```

### Pub/Sub Characteristics

1. **Fire-and-forget:** The publisher gets back the count of subscribers who received the message, but there is no acknowledgment or retry.
2. **No persistence:** Messages are never written to disk or stored in memory beyond delivery.
3. **No history:** A new subscriber cannot see messages published before it subscribed.
4. **Blocking model:** A subscribed client enters a special state where it can only execute SUBSCRIBE, PSUBSCRIBE, UNSUBSCRIBE, PUNSUBSCRIBE, and PING.
5. **Pattern subscriptions:** `PSUBSCRIBE news.*` matches `news.sports`, `news.tech`, etc.

### Pub/Sub in Azure Managed Redis

- Pub/Sub works across all tiers (Basic through Enterprise).
- In clustered mode (Premium/Enterprise), Pub/Sub messages are broadcast to all nodes — subscribers on any node receive the message regardless of which node the publisher connects to.
- Pub/Sub does not consume memory (no storage), but high-throughput publishing can saturate network bandwidth.

**Exam tip:** In a clustered Redis deployment, Pub/Sub messages are propagated to all cluster nodes. This means Pub/Sub scales in terms of reach but NOT in terms of throughput — every node processes every published message.

### When to Use Pub/Sub

- **Cache invalidation:** Notify application instances to evict a stale key.
- **Real-time notifications:** Chat messages, live score updates, typing indicators.
- **Configuration changes:** Broadcast a config reload signal to all app instances.
- **Coordination signals:** Tell worker processes to start/stop/reconfigure.

### When NOT to Use Pub/Sub

- **Task queues:** Messages are lost if no worker is listening.
- **Event sourcing:** No replay capability.
- **Reliable messaging:** No acknowledgment or retry mechanism.
- **Offline consumers:** Subscribers that disconnect miss all messages during the outage.

---

## 3. Redis Streams

### What Are Streams?

Redis Streams are an append-only log data structure introduced in Redis 5.0. Each stream is a sequence of entries, where each entry has a unique auto-generated ID and a set of field-value pairs.

```
Stream: events:orders
┌─────────────────────┬──────────────────────────────┐
│ ID                  │ Fields                       │
├─────────────────────┼──────────────────────────────┤
│ 1713000000000-0     │ action=created orderId=1001  │
│ 1713000000001-0     │ action=paid    orderId=1001  │
│ 1713000000002-0     │ action=created orderId=1002  │
│ 1713000000003-0     │ action=shipped orderId=1001  │
└─────────────────────┴──────────────────────────────┘
```

### Stream Entry IDs

Every entry has an ID in the format `<millisecondsTimestamp>-<sequenceNumber>`:

- `1713000000000-0` — first entry at that millisecond
- `1713000000000-1` — second entry at the same millisecond
- IDs are always increasing — the log is strictly ordered
- You can let Redis auto-generate IDs with `*` or provide your own (must be greater than the last ID)

Special IDs used in commands:

| ID | Meaning |
|----|---------|
| `*` | Auto-generate (used in XADD) |
| `0` | The very beginning of the stream |
| `$` | The current last ID (only new entries from now on) |
| `>` | In XREADGROUP: entries never delivered to this consumer |
| `-` | Minimum possible ID (used in XRANGE) |
| `+` | Maximum possible ID (used in XRANGE) |

### Core Stream Commands

#### Adding entries

```
XADD events:orders * action created orderId 1001
-- Returns: "1713000000000-0" (auto-generated ID)

XADD events:orders MAXLEN ~ 10000 * action paid orderId 1001
-- Add with approximate trimming (keep ~10,000 entries)
```

#### Reading entries

```
XRANGE events:orders - +                    -- all entries (oldest to newest)
XRANGE events:orders 1713000000000-0 +      -- from a specific ID onward
XRANGE events:orders - + COUNT 10           -- first 10 entries
XREVRANGE events:orders + -                 -- all entries (newest to oldest)

XREAD COUNT 5 STREAMS events:orders 0       -- read from beginning
XREAD COUNT 5 STREAMS events:orders $       -- only new entries (non-blocking)
XREAD BLOCK 5000 COUNT 5 STREAMS events:orders $
-- block up to 5 seconds waiting for new entries
```

#### Stream metadata

```
XLEN events:orders                          -- number of entries
XINFO STREAM events:orders                  -- stream metadata
XINFO GROUPS events:orders                  -- consumer groups on this stream
XINFO CONSUMERS events:orders mygroup       -- consumers in a group
```

#### Trimming

```
XTRIM events:orders MAXLEN 10000            -- exact: keep last 10,000 entries
XTRIM events:orders MAXLEN ~ 10000          -- approximate: more efficient, keeps ~10,000
XTRIM events:orders MINID 1713000000000-0   -- remove entries older than this ID
```

**Exam tip:** Always prefer approximate trimming (`MAXLEN ~`) over exact trimming in production. Exact trimming scans and deletes entries one by one; approximate trimming removes entries in bulk by trimming entire radix tree nodes, which is O(1) per node.

---

## 4. Consumer Groups

### Why Consumer Groups?

Without consumer groups, every consumer reading from a stream sees **all** messages. Consumer groups distribute messages across multiple consumers so that each message is processed by **exactly one consumer** in the group — enabling parallel processing.

```
                          Consumer Group: "order-processors"
                         ┌─────────────────────────────────┐
Stream ──────────────────│  Consumer A  ←── msg 1, msg 4   │
  events:orders          │  Consumer B  ←── msg 2, msg 5   │
                         │  Consumer C  ←── msg 3, msg 6   │
                         └─────────────────────────────────┘
```

Multiple consumer groups can read from the same stream independently. Each group maintains its own cursor (last-delivered-ID) and each group sees every message.

### Consumer Group Commands

#### Create a consumer group

```
XGROUP CREATE events:orders order-processors 0
-- Start reading from the beginning of the stream

XGROUP CREATE events:orders order-processors $
-- Start reading only new messages (skip existing)

XGROUP CREATE events:orders order-processors 0 MKSTREAM
-- Create the stream if it doesn't exist
```

#### Read as a consumer in a group

```
XREADGROUP GROUP order-processors consumer-1 COUNT 10 STREAMS events:orders >
-- Read up to 10 entries never delivered to any consumer in this group
-- ">" means: give me only NEW (undelivered) entries

XREADGROUP GROUP order-processors consumer-1 COUNT 10 STREAMS events:orders 0
-- Re-read entries that were delivered to consumer-1 but NOT YET acknowledged
-- "0" means: give me my pending entries
```

#### Acknowledge processing

```
XACK events:orders order-processors 1713000000000-0
-- Acknowledge that this entry has been successfully processed
-- Removes it from this consumer's pending entries list (PEL)
```

### The Pending Entries List (PEL)

When a consumer reads a message via XREADGROUP, the message is added to that consumer's **Pending Entries List (PEL)**. The message stays in the PEL until acknowledged with XACK.

```
XPENDING events:orders order-processors
-- Summary: total pending, min ID, max ID, consumer counts

XPENDING events:orders order-processors - + 10
-- Detail: up to 10 pending entries with consumer name, idle time, delivery count
```

Each pending entry tracks:
- **Entry ID** — which message
- **Consumer name** — who has it
- **Idle time** — milliseconds since last delivery
- **Delivery count** — how many times it has been delivered

**Exam tip:** The PEL is the mechanism that enables at-least-once delivery. A message remains pending until XACK is called. If a consumer crashes, the message can be reclaimed by another consumer.

### Claiming Abandoned Messages

If a consumer crashes, its pending messages become "stuck." Other consumers can claim them:

```
XCLAIM events:orders order-processors consumer-2 60000 1713000000000-0
-- Transfer entry 1713000000000-0 to consumer-2
-- Only if it has been idle for at least 60000ms (60 seconds)
-- Resets the idle time, increments delivery count

XAUTOCLAIM events:orders order-processors consumer-2 60000 0
-- Automatically claim ALL entries idle for >= 60 seconds
-- Starts scanning from ID "0"
-- Returns: [next-scan-ID, claimed-entries, deleted-entries]
```

**Exam tip:** `XAUTOCLAIM` (Redis 6.2+) is preferred over manual `XCLAIM` because it automatically scans the PEL and claims all idle entries in one call. This is the recommended approach for building reliable consumers.

---

## 5. Delivery Guarantees

### Pub/Sub: At-Most-Once

- Messages are delivered to connected subscribers at the time of publishing.
- No retry, no persistence, no acknowledgment.
- If a subscriber is disconnected, it misses the message permanently.
- A message is delivered **at most once** to each subscriber.

### Streams without Consumer Groups: At-Most-Once (Effectively)

- Consumers track their own position. If a consumer crashes, it may re-read from a saved offset, but there is no server-side tracking.
- No PEL, no XACK — the consumer is responsible for its own bookkeeping.

### Streams with Consumer Groups: At-Least-Once

- The server tracks which messages have been delivered to which consumer (PEL).
- A message stays pending until explicitly acknowledged with XACK.
- If a consumer crashes, the message can be reclaimed by another consumer via XCLAIM/XAUTOCLAIM.
- A message may be delivered **more than once** if the consumer processes it but crashes before calling XACK.

**This is why idempotent processing is critical.** Your message handler must be safe to execute multiple times for the same message.

### Achieving Effectively-Once Processing

Since Redis Streams provide at-least-once delivery, you must add application-level deduplication:

1. **Idempotent operations:** Design handlers so that processing the same message twice produces the same result (e.g., `SET` is idempotent, `INCR` is not).
2. **Deduplication with message IDs:** Store processed message IDs in a set and check before processing:
   ```
   SISMEMBER processed:orders 1713000000000-0
   -- If 1, skip; if 0, process and SADD
   ```
3. **Database-level idempotency:** Use upserts or conditional writes (e.g., `INSERT ... ON CONFLICT DO NOTHING`).

**Exam tip:** Redis Streams do NOT provide exactly-once delivery. If the exam asks for exactly-once semantics, the answer involves consumer groups (at-least-once) PLUS application-level idempotency checks.

---

## 6. Stream Architecture Patterns

### Simple Producer/Consumer

One producer appends events; one consumer reads them sequentially.

```
Producer  ──XADD──►  Stream  ──XREAD──►  Consumer
```

- Consumer tracks its own last-read ID.
- No consumer group needed.
- Suitable for single-consumer scenarios (e.g., audit log reader).

### Fan-Out with Consumer Groups

One producer, multiple consumers processing in parallel. Each message goes to exactly one consumer in the group.

```
Producer  ──XADD──►  Stream  ──XREADGROUP──►  Consumer A (1/3 of messages)
                                              Consumer B (1/3 of messages)
                                              Consumer C (1/3 of messages)
```

- Use XACK after processing.
- Use XAUTOCLAIM for failure recovery.
- Suitable for task queues, order processing, notification dispatch.

### Fan-Out to Multiple Groups

One stream consumed by multiple independent consumer groups. Each group processes all messages independently.

```
                     ┌── Group: "billing"   ──► Consumer B1, B2
Stream  ─────────────┤
                     └── Group: "analytics" ──► Consumer A1, A2
```

- Each group has its own cursor and PEL.
- Billing processes every order for invoicing; analytics processes every order for reporting.
- Groups are independent — one group's XACK does not affect another.

### Pub/Sub for Cache Invalidation

```
App Instance 1  ──PUBLISH "invalidate:product:42"──►  Channel
App Instance 2  ◄──SUBSCRIBE "invalidate:*"────────── Channel
App Instance 3  ◄──SUBSCRIBE "invalidate:*"────────── Channel
```

- All instances receive the invalidation signal.
- If an instance is down, it misses the signal — acceptable because it will eventually load fresh data from the database.

---

## 7. Streams in Azure Managed Redis

### Tier Support

- Streams are available on **all tiers** (Basic through Enterprise).
- Consumer groups work on all tiers.
- In clustered mode, a stream lives on one shard (determined by the key's hash slot). All consumers of that stream connect to the same shard.

### Memory Considerations

- Stream entries consume memory. Unlike Pub/Sub, streams grow until trimmed.
- Use `MAXLEN ~` or `MINID` trimming to cap memory usage.
- Monitor stream length with `XLEN` and memory with `MEMORY USAGE streamkey`.
- Set appropriate `maxmemory-policy` — streams are regular keys and subject to eviction.

**Exam tip:** If a stream has no TTL and the eviction policy is `volatile-lru`, the stream will never be evicted even when memory is full. Either set a TTL on stream keys or use `allkeys-lru`.

### Performance Tips

- **Batch reads:** Use `COUNT` parameter in XREADGROUP to read multiple entries per call.
- **Block efficiently:** Use `BLOCK` parameter to avoid polling loops.
- **Trim proactively:** Use `XADD ... MAXLEN ~` to trim on write rather than running periodic XTRIM.
- **Monitor PEL size:** Large PELs indicate consumer issues — check with `XPENDING`.

---

## 8. C# Implementation with StackExchange.Redis

### Pub/Sub in C#

```csharp
// Get the subscriber interface
ISubscriber sub = redis.GetSubscriber();

// Subscribe to a channel
await sub.SubscribeAsync(RedisChannel.Literal("notifications"), (channel, message) =>
{
    Console.WriteLine($"Received on {channel}: {message}");
});

// Publish a message
long receivers = await sub.PublishAsync(RedisChannel.Literal("notifications"), "Hello!");
Console.WriteLine($"Message delivered to {receivers} subscribers");

// Pattern subscription
await sub.SubscribeAsync(RedisChannel.Pattern("events:*"), (channel, message) =>
{
    Console.WriteLine($"Pattern match on {channel}: {message}");
});
```

### Streams in C#

```csharp
IDatabase db = redis.GetDatabase();

// Add an entry to a stream
var entryId = await db.StreamAddAsync("events:orders", new NameValueEntry[]
{
    new("action", "created"),
    new("orderId", "1001"),
    new("amount", "99.99")
});
// entryId = "1713000000000-0"

// Read entries from the beginning
var entries = await db.StreamReadAsync("events:orders", "0", count: 10);
foreach (var entry in entries)
{
    Console.WriteLine($"ID: {entry.Id}");
    foreach (var field in entry.Values)
        Console.WriteLine($"  {field.Name} = {field.Value}");
}
```

### Consumer Groups in C#

```csharp
// Create a consumer group (start from beginning)
await db.StreamCreateConsumerGroupAsync("events:orders", "order-processors", "0");

// Read as a consumer in the group (only new/undelivered entries)
var entries = await db.StreamReadGroupAsync(
    "events:orders", "order-processors", "consumer-1",
    count: 10);

foreach (var entry in entries)
{
    // Process the entry
    Console.WriteLine($"Processing {entry.Id}");

    // Acknowledge successful processing
    await db.StreamAcknowledgeAsync("events:orders", "order-processors", entry.Id);
}
```

### Claiming Pending Messages in C#

```csharp
// Check for pending entries
var pending = await db.StreamPendingMessagesAsync(
    "events:orders", "order-processors", count: 10,
    consumerName: RedisValue.Null);

// Auto-claim entries idle for > 60 seconds
var claimed = await db.StreamAutoClaimAsync(
    "events:orders", "order-processors", "consumer-2",
    minIdleTimeInMs: 60000, startId: "0");

foreach (var entry in claimed.ClaimedEntries)
{
    Console.WriteLine($"Claimed: {entry.Id}");
    // Process and acknowledge
    await db.StreamAcknowledgeAsync("events:orders", "order-processors", entry.Id);
}
```

**Exam tip:** StackExchange.Redis uses `StreamReadGroupAsync` (not `XReadGroup`). The method names follow .NET naming conventions, not Redis command names. Know the mapping: XADD → `StreamAddAsync`, XREADGROUP → `StreamReadGroupAsync`, XACK → `StreamAcknowledgeAsync`.

---

## 9. Integration with Azure Services

### Azure Functions with Redis Triggers

Azure Functions can trigger on Redis Pub/Sub messages and Stream entries using the Redis trigger binding (preview):

- **Pub/Sub trigger:** Function invoked for each message on a channel.
- **Streams trigger:** Function invoked for each new stream entry.

This enables serverless event processing without managing consumer infrastructure.

### Background Services in ASP.NET Core

For long-running consumers, implement `IHostedService` or `BackgroundService`:

```csharp
public class OrderStreamConsumer : BackgroundService
{
    private readonly IDatabase _db;
    private readonly string _stream = "events:orders";
    private readonly string _group = "order-processors";
    private readonly string _consumer;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _consumer = $"consumer-{Environment.MachineName}";

        // Ensure group exists
        try { await _db.StreamCreateConsumerGroupAsync(_stream, _group, "0"); }
        catch (RedisServerException ex) when (ex.Message.Contains("BUSYGROUP")) { }

        while (!stoppingToken.IsCancellationRequested)
        {
            var entries = await _db.StreamReadGroupAsync(
                _stream, _group, _consumer, count: 10);

            if (entries.Length == 0)
            {
                await Task.Delay(1000, stoppingToken);
                continue;
            }

            foreach (var entry in entries)
            {
                await ProcessOrderAsync(entry);
                await _db.StreamAcknowledgeAsync(_stream, _group, entry.Id);
            }
        }
    }
}
```

**Exam tip:** The `BUSYGROUP` error means the consumer group already exists. In production, always catch this error when calling `XGROUP CREATE` to handle the case where the group was already created by another instance.
