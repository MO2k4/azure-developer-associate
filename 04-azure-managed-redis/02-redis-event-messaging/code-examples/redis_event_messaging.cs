// Redis Event Messaging — C# Examples with StackExchange.Redis
// NuGet packages: StackExchange.Redis
//
// These examples demonstrate Pub/Sub, Streams, and Consumer Groups
// for the AI-200 Azure Developer Associate exam.

using StackExchange.Redis;

// === Connection Setup ===
// Reuse a singleton ConnectionMultiplexer (same as data operations)
string connString = Environment.GetEnvironmentVariable("REDIS_CONN")
    ?? "localhost:6379";

ConnectionMultiplexer redis = ConnectionMultiplexer.Connect(connString);
IDatabase db = redis.GetDatabase();
ISubscriber sub = redis.GetSubscriber();

// ============================================================
// 1. PUB/SUB — Fire-and-Forget Broadcasting
// ============================================================

// Subscribe to a specific channel
await sub.SubscribeAsync(RedisChannel.Literal("cache:invalidate"), (channel, message) =>
{
    Console.WriteLine($"Cache invalidation: {message}");
    // Example: remove key from local in-memory cache
});

// Subscribe with a pattern (matches cache:invalidate:products, cache:invalidate:users, etc.)
await sub.SubscribeAsync(RedisChannel.Pattern("cache:invalidate:*"), (channel, message) =>
{
    Console.WriteLine($"Targeted invalidation on {channel}: {message}");
});

// Publish a cache invalidation signal
long receivers = await sub.PublishAsync(
    RedisChannel.Literal("cache:invalidate"), "product:42");
// receivers = number of clients that received the message

// Publish to a targeted channel
await sub.PublishAsync(
    RedisChannel.Literal("cache:invalidate:products"), "product:42");

// Unsubscribe when done
await sub.UnsubscribeAsync(RedisChannel.Literal("cache:invalidate"));

// ============================================================
// 2. STREAMS — Durable Event Log
// ============================================================

string streamKey = "events:orders";

// --- Produce entries ---

// Add an entry with auto-generated ID
RedisValue entryId = await db.StreamAddAsync(streamKey, new NameValueEntry[]
{
    new("action", "created"),
    new("orderId", "ORD-1001"),
    new("customerId", "CUST-500"),
    new("amount", "149.99")
});
Console.WriteLine($"Added: {entryId}");

// Add with approximate trimming (cap stream at ~50,000 entries)
await db.StreamAddAsync(streamKey, new NameValueEntry[]
{
    new("action", "paid"),
    new("orderId", "ORD-1001"),
    new("paymentMethod", "credit_card")
}, maxLength: 50000, useApproximateMaxLength: true);

// --- Read entries ---

// Read all entries from beginning
StreamEntry[] allEntries = await db.StreamRangeAsync(streamKey, "-", "+");
foreach (StreamEntry entry in allEntries)
{
    Console.WriteLine($"{entry.Id}:");
    foreach (NameValueEntry field in entry.Values)
        Console.WriteLine($"  {field.Name} = {field.Value}");
}

// Read last 5 entries (newest first)
StreamEntry[] latest = await db.StreamRangeAsync(
    streamKey, "-", "+", count: 5, messageOrder: Order.Descending);

// Read from a specific position onward
StreamEntry[] fromPosition = await db.StreamReadAsync(streamKey, "0", count: 10);

// --- Stream metadata ---

StreamInfo info = await db.StreamInfoAsync(streamKey);
Console.WriteLine($"Length: {info.Length}");
Console.WriteLine($"First: {info.FirstEntry.Id}");
Console.WriteLine($"Last: {info.LastEntry.Id}");

long length = await db.StreamLengthAsync(streamKey);

// --- Trim ---

// Keep approximately 10,000 entries
await db.StreamTrimAsync(streamKey, maxLength: 10000, useApproximateMaxLength: true);

// ============================================================
// 3. CONSUMER GROUPS — Distributed Processing
// ============================================================

string groupName = "order-processors";
string consumerName = $"consumer-{Environment.MachineName}";

// --- Create consumer group ---
// Always handle BUSYGROUP (group already exists)
try
{
    await db.StreamCreateConsumerGroupAsync(streamKey, groupName, "0");
}
catch (RedisServerException ex) when (ex.Message.Contains("BUSYGROUP"))
{
    // Group already exists — this is expected in multi-instance deployments
}

// --- Read new entries as a consumer ---
StreamEntry[] entries = await db.StreamReadGroupAsync(
    streamKey, groupName, consumerName, count: 10);

foreach (StreamEntry entry in entries)
{
    string action = entry["action"]!;
    string orderId = entry["orderId"]!;

    Console.WriteLine($"Processing {entry.Id}: {action} for {orderId}");

    // Process the entry (your business logic here)

    // Acknowledge successful processing
    await db.StreamAcknowledgeAsync(streamKey, groupName, entry.Id);
}

// --- Re-read pending entries (unacknowledged) ---
StreamEntry[] pending = await db.StreamReadGroupAsync(
    streamKey, groupName, consumerName, count: 10, position: "0");
// position: "0" means re-read my pending entries

// --- Check pending summary ---
StreamPendingInfo pendingInfo = await db.StreamPendingAsync(streamKey, groupName);
Console.WriteLine($"Total pending: {pendingInfo.PendingMessageCount}");

// --- Check pending details ---
StreamPendingMessageInfo[] pendingDetails = await db.StreamPendingMessagesAsync(
    streamKey, groupName, count: 10, consumerName: RedisValue.Null);

foreach (StreamPendingMessageInfo p in pendingDetails)
{
    Console.WriteLine($"Pending: {p.MessageId} consumer={p.ConsumerName} " +
                      $"idle={p.IdleTimeInMilliseconds}ms deliveries={p.DeliveryCount}");
}

// --- Auto-claim idle entries (failure recovery) ---
StreamAutoClaimResult claimed = await db.StreamAutoClaimAsync(
    streamKey, groupName, consumerName,
    minIdleTimeInMs: 60_000,  // 60 seconds
    startId: "0");

foreach (StreamEntry entry in claimed.ClaimedEntries)
{
    Console.WriteLine($"Reclaimed: {entry.Id}");
    // Process and acknowledge
    await db.StreamAcknowledgeAsync(streamKey, groupName, entry.Id);
}

// ============================================================
// 4. IDEMPOTENT PROCESSING — Handling At-Least-Once Delivery
// ============================================================

// Track processed message IDs to prevent duplicate processing
string processedSetKey = "processed:orders";

async Task ProcessOrderIdempotently(StreamEntry entry)
{
    string messageId = entry.Id!;

    // Check if already processed
    bool alreadyProcessed = await db.SetContainsAsync(processedSetKey, messageId);
    if (alreadyProcessed)
    {
        Console.WriteLine($"Skipping duplicate: {messageId}");
        await db.StreamAcknowledgeAsync(streamKey, groupName, entry.Id);
        return;
    }

    // Process the entry
    string orderId = entry["orderId"]!;
    Console.WriteLine($"Processing order: {orderId}");

    // Mark as processed (with TTL so the set doesn't grow unbounded)
    await db.SetAddAsync(processedSetKey, messageId);
    await db.KeyExpireAsync(processedSetKey, TimeSpan.FromHours(24));

    // Acknowledge
    await db.StreamAcknowledgeAsync(streamKey, groupName, entry.Id);
}

// ============================================================
// 5. DEAD-LETTER HANDLING — Poison Message Detection
// ============================================================

string deadLetterStream = "events:orders:dead-letter";
int maxDeliveryCount = 5;

async Task ProcessWithDeadLetter(StreamEntry entry, StreamPendingMessageInfo pendingMsgInfo)
{
    if (pendingMsgInfo.DeliveryCount > maxDeliveryCount)
    {
        // Move to dead-letter stream
        await db.StreamAddAsync(deadLetterStream, new NameValueEntry[]
        {
            new("original_id", entry.Id!),
            new("original_stream", streamKey),
            new("delivery_count", pendingMsgInfo.DeliveryCount.ToString()),
            new("action", entry["action"]!),
            new("orderId", entry["orderId"]!)
        });

        // Acknowledge to remove from PEL
        await db.StreamAcknowledgeAsync(streamKey, groupName, entry.Id);
        Console.WriteLine($"Dead-lettered: {entry.Id} after {pendingMsgInfo.DeliveryCount} attempts");
        return;
    }

    // Normal processing
    Console.WriteLine($"Processing: {entry.Id} (attempt {pendingMsgInfo.DeliveryCount})");
    await db.StreamAcknowledgeAsync(streamKey, groupName, entry.Id);
}

// ============================================================
// 6. BACKGROUND SERVICE PATTERN — Long-Running Consumer
// ============================================================

// This pattern is used in ASP.NET Core BackgroundService / IHostedService.
// Below is the core loop (omitting the class boilerplate for clarity).

async Task ConsumerLoop(CancellationToken stoppingToken)
{
    string consumer = $"worker-{Environment.MachineName}";

    // Ensure group exists
    try
    {
        await db.StreamCreateConsumerGroupAsync(
            streamKey, groupName, "0", createStream: true);
    }
    catch (RedisServerException ex) when (ex.Message.Contains("BUSYGROUP")) { }

    while (!stoppingToken.IsCancellationRequested)
    {
        // 1. First, reclaim any abandoned entries from crashed consumers
        var autoClaimed = await db.StreamAutoClaimAsync(
            streamKey, groupName, consumer,
            minIdleTimeInMs: 30_000, startId: "0");

        foreach (var entry in autoClaimed.ClaimedEntries)
        {
            await ProcessOrderIdempotently(entry);
        }

        // 2. Then, read new entries
        var newEntries = await db.StreamReadGroupAsync(
            streamKey, groupName, consumer, count: 10);

        if (newEntries.Length == 0)
        {
            // No new entries — wait before polling again
            await Task.Delay(1000, stoppingToken);
            continue;
        }

        foreach (var entry in newEntries)
        {
            await ProcessOrderIdempotently(entry);
        }
    }
}

// Cleanup
redis.Dispose();
