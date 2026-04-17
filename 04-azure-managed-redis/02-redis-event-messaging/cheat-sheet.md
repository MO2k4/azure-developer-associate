# Cheat Sheet - Redis Event Messaging

## Redis Pub/Sub Commands

```bash
# Subscribe to channels
SUBSCRIBE channel1 channel2           # Subscribe to specific channels
PSUBSCRIBE "events:*"                 # Subscribe to channels matching pattern

# Publish
PUBLISH channel1 "message payload"    # Publish (returns subscriber count)

# Unsubscribe
UNSUBSCRIBE channel1                  # Unsubscribe from channel
PUNSUBSCRIBE "events:*"              # Unsubscribe from pattern

# Check active channels
PUBSUB CHANNELS                       # List channels with active subscribers
PUBSUB CHANNELS "events:*"           # Filter by pattern
PUBSUB NUMSUB channel1 channel2      # Subscriber count per channel
```

## Redis Streams — Core Commands

### Adding Entries

```bash
XADD stream * field1 val1 field2 val2         # Add with auto-generated ID
XADD stream MAXLEN ~ 10000 * field1 val1      # Add + approximate trim
XADD stream MAXLEN 10000 * field1 val1        # Add + exact trim
XADD stream MINID ~ 1713000000000-0 * f1 v1  # Trim by minimum ID
```

### Reading Entries

```bash
XRANGE stream - +                    # All entries (oldest → newest)
XRANGE stream - + COUNT 10           # First 10 entries
XRANGE stream 1713000000000-0 +      # From specific ID onward
XREVRANGE stream + -                 # All entries (newest → oldest)
XREVRANGE stream + - COUNT 5         # Last 5 entries

XREAD COUNT 5 STREAMS stream 0       # Read from beginning
XREAD COUNT 5 STREAMS stream $       # Only future entries (non-blocking)
XREAD BLOCK 5000 COUNT 5 STREAMS stream $  # Block up to 5s for new entries

# Multi-stream read
XREAD COUNT 5 STREAMS stream1 stream2 0 0
```

### Stream Metadata

```bash
XLEN stream                          # Entry count
XINFO STREAM stream                  # Stream details (length, first/last entry, etc.)
XINFO STREAM stream FULL             # Full details including PEL
XINFO GROUPS stream                  # List consumer groups
XINFO CONSUMERS stream groupname     # List consumers in a group
```

### Trimming

```bash
XTRIM stream MAXLEN 10000            # Keep exactly 10,000 entries
XTRIM stream MAXLEN ~ 10000          # Keep approximately 10,000 (faster)
XTRIM stream MINID 1713000000000-0   # Remove entries older than ID
```

### Deleting Entries

```bash
XDEL stream 1713000000000-0          # Delete specific entry (marks as deleted)
```

## Consumer Group Commands

```bash
# Create
XGROUP CREATE stream groupname 0             # Read from beginning
XGROUP CREATE stream groupname $             # Read only new entries
XGROUP CREATE stream groupname 0 MKSTREAM    # Create stream if not exists

# Read as consumer
XREADGROUP GROUP groupname consumer1 COUNT 10 STREAMS stream >
# ">" = only undelivered entries

XREADGROUP GROUP groupname consumer1 COUNT 10 STREAMS stream 0
# "0" = re-read my pending (unacknowledged) entries

XREADGROUP GROUP groupname consumer1 BLOCK 5000 COUNT 10 STREAMS stream >
# Block up to 5 seconds for new entries

# Acknowledge
XACK stream groupname 1713000000000-0          # Acknowledge one entry
XACK stream groupname id1 id2 id3              # Acknowledge multiple

# Pending entries
XPENDING stream groupname                      # Summary (count, min/max ID, consumers)
XPENDING stream groupname - + 10               # Detail: 10 oldest pending entries
XPENDING stream groupname - + 10 consumer1     # Pending for specific consumer

# Claim abandoned entries
XCLAIM stream groupname consumer2 60000 id1 id2
# Claim entries idle > 60s, assign to consumer2

XAUTOCLAIM stream groupname consumer2 60000 0
# Auto-claim all entries idle > 60s, starting from ID 0

# Manage consumers
XGROUP DELCONSUMER stream groupname consumer1  # Remove a consumer
XGROUP SETID stream groupname 0                # Reset group cursor to beginning
XGROUP DESTROY stream groupname                # Delete the group entirely
```

## C# StackExchange.Redis Snippets

```csharp
// NuGet: StackExchange.Redis

// --- Pub/Sub ---
ISubscriber sub = redis.GetSubscriber();

// Subscribe
await sub.SubscribeAsync(RedisChannel.Literal("notifications"), (channel, message) =>
{
    Console.WriteLine($"{channel}: {message}");
});

// Pattern subscribe
await sub.SubscribeAsync(RedisChannel.Pattern("events:*"), (channel, message) =>
{
    Console.WriteLine($"{channel}: {message}");
});

// Publish
long receivers = await sub.PublishAsync(
    RedisChannel.Literal("notifications"), "payload");

// Unsubscribe
await sub.UnsubscribeAsync(RedisChannel.Literal("notifications"));
await sub.UnsubscribeAllAsync();

// --- Streams: Produce ---
var entryId = await db.StreamAddAsync("mystream", new NameValueEntry[]
{
    new("action", "created"),
    new("orderId", "1001")
});

// Add with trim
var entryId2 = await db.StreamAddAsync("mystream", new NameValueEntry[]
{
    new("action", "updated"),
    new("orderId", "1001")
}, maxLength: 10000, useApproximateMaxLength: true);

// --- Streams: Consume (no group) ---
var entries = await db.StreamReadAsync("mystream", "0", count: 10);
foreach (var entry in entries)
    Console.WriteLine($"{entry.Id}: {entry.Values[0].Value}");

// --- Streams: Consumer Groups ---
// Create group
try
{
    await db.StreamCreateConsumerGroupAsync("mystream", "mygroup", "0");
}
catch (RedisServerException ex) when (ex.Message.Contains("BUSYGROUP"))
{
    // Group already exists — safe to ignore
}

// Read as consumer (new entries only)
var groupEntries = await db.StreamReadGroupAsync(
    "mystream", "mygroup", "consumer-1", count: 10);

// Read pending (unacknowledged) entries for this consumer
var pendingEntries = await db.StreamReadGroupAsync(
    "mystream", "mygroup", "consumer-1", count: 10, position: "0");

// Acknowledge
await db.StreamAcknowledgeAsync("mystream", "mygroup", entryId);

// Check pending
var pendingInfo = await db.StreamPendingAsync("mystream", "mygroup");
Console.WriteLine($"Total pending: {pendingInfo.PendingMessageCount}");

// Auto-claim idle entries
var claimed = await db.StreamAutoClaimAsync(
    "mystream", "mygroup", "consumer-2",
    minIdleTimeInMs: 60000, startId: "0");

// Stream info
var info = await db.StreamInfoAsync("mystream");
Console.WriteLine($"Length: {info.Length}, First: {info.FirstEntry.Id}");

// Trim
await db.StreamTrimAsync("mystream", maxLength: 10000, useApproximateMaxLength: true);

// Delete entry
await db.StreamDeleteAsync("mystream", new RedisValue[] { entryId });
```

---

## Command ↔ C# Method Mapping

| Redis Command | StackExchange.Redis Method |
|---------------|---------------------------|
| `XADD` | `StreamAddAsync` |
| `XREAD` | `StreamReadAsync` |
| `XRANGE` | `StreamRangeAsync` |
| `XREVRANGE` | `StreamRangeAsync` (with `Order.Descending`) |
| `XLEN` | `StreamLengthAsync` |
| `XINFO STREAM` | `StreamInfoAsync` |
| `XGROUP CREATE` | `StreamCreateConsumerGroupAsync` |
| `XREADGROUP` | `StreamReadGroupAsync` |
| `XACK` | `StreamAcknowledgeAsync` |
| `XPENDING` | `StreamPendingAsync` / `StreamPendingMessagesAsync` |
| `XCLAIM` | `StreamClaimAsync` |
| `XAUTOCLAIM` | `StreamAutoClaimAsync` |
| `XTRIM` | `StreamTrimAsync` |
| `XDEL` | `StreamDeleteAsync` |
| `SUBSCRIBE` | `SubscribeAsync` (on `ISubscriber`) |
| `PUBLISH` | `PublishAsync` (on `ISubscriber`) |

---

## Important Defaults

### Pub/Sub Defaults

| Setting | Value |
|---------|-------|
| Message persistence | None — fire-and-forget |
| Delivery guarantee | At-most-once |
| Cluster behavior | Messages broadcast to all nodes |
| Max message size | 512 MB (Redis string limit) |
| Client state | Subscribed client can only run SUB/UNSUB/PING |

### Streams Defaults

| Setting | Value |
|---------|-------|
| Entry ID format | `<ms-timestamp>-<seq>` (auto-generated with `*`) |
| Max stream length | Unlimited (until memory full) |
| Consumer group delivery | At-least-once |
| XREADGROUP default | `>` reads only new entries |
| Pending entry tracking | Automatic via PEL |
| Idle time unit (XCLAIM) | Milliseconds |

---

## Common Exam Gotchas

### Pub/Sub Gotchas

1. **No persistence** — if no subscriber is listening, the message is lost forever.
2. **Subscribed client is restricted** — cannot execute normal commands (GET, SET, etc.).
3. **Pattern subscriptions match channel names** — `PSUBSCRIBE news.*` matches `news.sports`, `news.tech`.
4. **PUBLISH returns 0** when no subscribers are listening — the message is still "published" but lost.
5. **Clustered Redis broadcasts Pub/Sub** to all nodes — this is a feature, not a bug.

### Streams Gotchas

1. **Streams grow indefinitely** unless trimmed — always use `MAXLEN ~` or `MINID` to cap size.
2. **`>` vs `0` in XREADGROUP** — `>` reads new entries; `0` re-reads pending entries. Confusing these causes missed or double-processed messages.
3. **XACK is required** — without it, messages stay in the PEL and appear "stuck."
4. **XDEL does not remove from PEL** — it marks the entry as deleted in the stream, but pending entries still reference it.
5. **Consumer groups are per-stream** — you cannot have one group spanning multiple streams.
6. **BUSYGROUP error** — `XGROUP CREATE` throws if the group already exists. Always catch this in production code.
7. **XAUTOCLAIM returns deleted IDs** — the third return value lists entries that were claimed but no longer exist in the stream (already trimmed/deleted).
8. **Delivery count increments on XCLAIM** — use this to detect poison messages (delivery count > threshold → send to dead-letter).

### Delivery Guarantee Gotchas

1. **At-least-once ≠ exactly-once** — consumer may process a message, crash before XACK, and another consumer re-processes it.
2. **Idempotency is your responsibility** — Redis does not deduplicate processing.
3. **Pub/Sub + Streams are complementary** — use Pub/Sub for instant notification that new data is available, Streams for reliable processing.
