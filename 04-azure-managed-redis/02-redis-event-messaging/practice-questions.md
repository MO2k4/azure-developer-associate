# Practice Questions - Redis Event Messaging

## Question 1 - Pub/Sub vs Streams

Your application processes order events that must not be lost, even if a consumer is temporarily offline. Multiple worker instances need to share the workload so each order is processed by exactly one worker. Which Redis messaging approach should you use?

- A) Pub/Sub with multiple subscribers
- B) Redis Streams with a consumer group
- C) Pub/Sub with pattern subscriptions
- D) Redis Lists with BRPOP

<details>
<summary>Answer</summary>

**B) Redis Streams with a consumer group**

Streams with consumer groups provide durable message storage (messages persist until trimmed), at-least-once delivery (messages remain pending until acknowledged), and work distribution (each message goes to exactly one consumer in the group). Pub/Sub would lose messages when a consumer is offline. Lists with BRPOP can distribute work but lack consumer group features like acknowledgment, pending entry tracking, and reclaiming abandoned messages.

</details>

---

## Question 2 - XREADGROUP Special IDs

A consumer calls `XREADGROUP GROUP mygroup consumer-1 COUNT 10 STREAMS events >`. What does the `>` ID mean?

- A) Read from the beginning of the stream
- B) Read from the end of the stream
- C) Read only entries never delivered to any consumer in this group
- D) Read entries pending for consumer-1

<details>
<summary>Answer</summary>

**C) Read only entries never delivered to any consumer in this group**

The `>` special ID in XREADGROUP means "give me entries that have not been delivered to any consumer in this group." This is how consumers receive new work. To re-read pending (unacknowledged) entries, use `0` instead of `>`. Using `$` would only make sense in XREAD (not XREADGROUP) to start from the current last entry.

</details>

---

## Question 3 - Message Acknowledgment

A consumer reads 5 entries from a stream via XREADGROUP, processes 3 of them, and then crashes before acknowledging any. What happens to the 5 entries?

- A) All 5 entries are lost
- B) All 5 entries remain in the consumer's Pending Entries List (PEL) and can be reclaimed
- C) Only the 3 processed entries are removed from the stream
- D) The consumer group automatically reassigns all 5 entries to another consumer

<details>
<summary>Answer</summary>

**B) All 5 entries remain in the consumer's Pending Entries List (PEL) and can be reclaimed**

When XREADGROUP delivers entries to a consumer, they are added to that consumer's PEL. They stay there until explicitly acknowledged with XACK. Since the consumer crashed without calling XACK, all 5 entries remain pending. Another consumer can reclaim them using XCLAIM or XAUTOCLAIM after the idle timeout. The entries are NOT automatically reassigned — another consumer must actively claim them.

</details>

---

## Question 4 - XAUTOCLAIM

Your consumer group has 3 consumers. Consumer-2 has been offline for 5 minutes and has 50 pending entries. You run: `XAUTOCLAIM events mygroup consumer-3 120000 0`. What happens?

- A) All 50 entries are immediately transferred to consumer-3
- B) Only entries that have been idle for at least 120 seconds are transferred to consumer-3
- C) Consumer-2 is removed from the group and all its entries go to consumer-3
- D) An error is returned because consumer-2 must be deleted first

<details>
<summary>Answer</summary>

**B) Only entries that have been idle for at least 120 seconds are transferred to consumer-3**

XAUTOCLAIM scans the PEL and transfers entries that have been idle for at least the specified time (120000ms = 120 seconds). Since consumer-2 has been offline for 5 minutes (300 seconds), all 50 entries exceed the 120-second threshold and will be claimed by consumer-3. However, the key point is that XAUTOCLAIM uses idle time as the criteria, not consumer status. Consumer-2 is NOT removed — it still exists in the group but has no more pending entries.

</details>

---

## Question 5 - Stream Trimming

Your Redis stream accumulates 1 million entries per day and you need to keep costs manageable. Which approach efficiently limits the stream to approximately the last 100,000 entries?

- A) `XTRIM events MAXLEN 100000`
- B) `XTRIM events MAXLEN ~ 100000`
- C) `XDEL` on entries older than the threshold
- D) Set a TTL on the stream key with `EXPIRE`

<details>
<summary>Answer</summary>

**B) `XTRIM events MAXLEN ~ 100000`**

Approximate trimming (`MAXLEN ~`) is the recommended approach. It trims entries in bulk by removing entire radix tree nodes, which is much more efficient than exact trimming. Exact trimming (`MAXLEN 100000`) removes entries one by one and is slower. XDEL marks individual entries as deleted but does not reclaim memory from the stream structure. Setting EXPIRE on the key would delete the entire stream (all entries), not trim old entries.

</details>

---

## Question 6 - Pub/Sub Delivery

You have 3 application instances subscribed to the channel `cache:invalidate`. You publish a message to this channel. How many instances receive the message?

- A) 1 (round-robin delivery)
- B) 3 (all subscribers receive every message)
- C) It depends on the Redis tier
- D) 0 (Pub/Sub requires consumer groups)

<details>
<summary>Answer</summary>

**B) 3 (all subscribers receive every message)**

Pub/Sub is a broadcast pattern — every subscriber on a channel receives every published message. This is fundamentally different from consumer groups in Streams, where each message goes to only one consumer. If you need round-robin distribution, use Streams with consumer groups. Pub/Sub delivery behavior is the same across all Azure Managed Redis tiers.

</details>

---

## Question 7 - Exactly-Once Processing

Your team needs to ensure each order event from a Redis Stream is processed exactly once. Which approach achieves this?

- A) Use Pub/Sub instead of Streams
- B) Use consumer groups with XACK — consumer groups guarantee exactly-once delivery
- C) Use consumer groups with XACK for at-least-once delivery, plus application-level idempotency checks
- D) Set the stream's maxlen to 1 so each message is automatically deleted after delivery

<details>
<summary>Answer</summary>

**C) Use consumer groups with XACK for at-least-once delivery, plus application-level idempotency checks**

Redis Streams with consumer groups provide at-least-once delivery, not exactly-once. A consumer might process a message and crash before calling XACK, causing re-delivery when another consumer claims it. To achieve effectively-once processing, combine consumer groups (at-least-once) with application-level idempotency — for example, tracking processed message IDs in a set, or using database upserts. Pub/Sub provides at-most-once (messages can be lost), which is the opposite of what's needed.

</details>

---

## Question 8 - Consumer Group Creation

You deploy 3 instances of your worker service. Each instance calls `XGROUP CREATE events:orders processors 0 MKSTREAM` on startup. The first instance succeeds. What happens when the second instance runs the same command?

- A) A second consumer group named "processors" is created
- B) The command succeeds silently (idempotent)
- C) Redis returns a BUSYGROUP error because the group already exists
- D) The existing group's cursor is reset to 0

<details>
<summary>Answer</summary>

**C) Redis returns a BUSYGROUP error because the group already exists**

XGROUP CREATE is NOT idempotent — it throws a BUSYGROUP error if the group name already exists on the stream. In production, always wrap this call in error handling that catches BUSYGROUP. In C# with StackExchange.Redis: `catch (RedisServerException ex) when (ex.Message.Contains("BUSYGROUP"))`. The MKSTREAM flag only creates the stream if it doesn't exist — it does not affect group creation behavior.

</details>

---

## Question 9 - Pub/Sub in Clustered Redis

You are running Azure Managed Redis Premium tier with 3 shards. A publisher connected to shard 1 publishes a message to channel `alerts`. A subscriber connected to shard 3 is listening on channel `alerts`. Does the subscriber receive the message?

- A) No — Pub/Sub messages are shard-local
- B) Yes — Pub/Sub messages are broadcast to all cluster nodes
- C) Only if the channel name hashes to shard 3
- D) Only if both publisher and subscriber are on the same node

<details>
<summary>Answer</summary>

**B) Yes — Pub/Sub messages are broadcast to all cluster nodes**

In a Redis cluster, Pub/Sub messages are propagated to all nodes regardless of which node the publisher or subscriber is connected to. This is different from regular key operations (like Streams), which are routed to the shard owning the key's hash slot. The trade-off is that Pub/Sub in a cluster does not scale in throughput — every node processes every published message.

</details>

---

## Question 10 - Pending Entry Detection

Your monitoring shows that a consumer group has entries with a delivery count of 15. What does this indicate, and what should you do?

- A) The entries have been read 15 times by the same consumer — this is normal
- B) The entries have been delivered/claimed 15 times without successful acknowledgment — they are likely poison messages
- C) 15 consumers have acknowledged the entries
- D) The entries were published 15 times by the producer

<details>
<summary>Answer</summary>

**B) The entries have been delivered/claimed 15 times without successful acknowledgment — they are likely poison messages**

The delivery count in the PEL tracks how many times an entry has been delivered to or claimed by consumers. A high delivery count means the entry has been repeatedly delivered but never acknowledged — consumers keep failing to process it. This is a poison message pattern. The solution is to implement a dead-letter mechanism: check the delivery count when claiming, and if it exceeds a threshold (e.g., 5), move the message to a separate dead-letter stream for investigation instead of processing it again.

</details>
