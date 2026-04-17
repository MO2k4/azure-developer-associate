# Hands-On Labs - Redis Event Messaging

## Prerequisites

- An active Azure subscription
- Azure CLI installed and configured (`az login`)
- .NET 8 SDK or later
- A terminal (bash or zsh)
- An Azure Cache for Redis instance (Standard tier or higher) — reuse the one from the Redis Data Operations lab, or provision a new one

### Initial Setup

If you already have a Redis instance from the previous module, reuse it:

```bash
# Reuse existing variables or set new ones
RESOURCE_GROUP="ai200-redis-lab"
LOCATION="eastus"
REDIS_NAME="ai200redis$RANDOM"

# Only if you need a new instance:
az group create --name $RESOURCE_GROUP --location $LOCATION

az redis create \
  --resource-group $RESOURCE_GROUP \
  --name $REDIS_NAME \
  --location $LOCATION \
  --sku Standard \
  --vm-size C1 \
  --enable-non-ssl-port false
```

Retrieve the connection string:

```bash
REDIS_HOST=$(az redis show \
  --resource-group $RESOURCE_GROUP --name $REDIS_NAME \
  --query hostName --output tsv)

REDIS_KEY=$(az redis list-keys \
  --resource-group $RESOURCE_GROUP --name $REDIS_NAME \
  --query primaryKey --output tsv)

REDIS_CONN="$REDIS_HOST:6380,password=$REDIS_KEY,ssl=True,abortConnect=False"
echo "Connection string built"
```

---

## Lab 1: Pub/Sub Messaging

### Objective

Publish and subscribe to Redis channels using StackExchange.Redis. Observe fire-and-forget delivery behavior.

### Step 1.1: Create the .NET Project

```bash
mkdir redis-messaging-lab && cd redis-messaging-lab
dotnet new console
dotnet add package StackExchange.Redis
```

### Step 1.2: Write the Pub/Sub Demo

Replace the contents of `Program.cs`:

```csharp
using StackExchange.Redis;

string connString = Environment.GetEnvironmentVariable("REDIS_CONN")
    ?? throw new InvalidOperationException("Set REDIS_CONN environment variable");

ConnectionMultiplexer redis = ConnectionMultiplexer.Connect(connString);

Console.WriteLine("Connected to Azure Cache for Redis\n");

// ===== Pub/Sub Demo =====
Console.WriteLine("=== Pub/Sub Demo ===\n");

ISubscriber sub = redis.GetSubscriber();
var receivedMessages = new List<string>();

// Subscribe to a channel
await sub.SubscribeAsync(RedisChannel.Literal("lab:notifications"), (channel, message) =>
{
    string msg = $"[{channel}] {message}";
    receivedMessages.Add(msg);
    Console.WriteLine($"  Received: {msg}");
});

Console.WriteLine("Subscribed to 'lab:notifications'");

// Subscribe with a pattern
await sub.SubscribeAsync(RedisChannel.Pattern("lab:events:*"), (channel, message) =>
{
    string msg = $"[{channel}] {message}";
    receivedMessages.Add(msg);
    Console.WriteLine($"  Received (pattern): {msg}");
});

Console.WriteLine("Subscribed to 'lab:events:*' pattern\n");

// Publish messages
Console.WriteLine("Publishing messages...");
long r1 = await sub.PublishAsync(
    RedisChannel.Literal("lab:notifications"), "Order #1001 created");
Console.WriteLine($"  Published to lab:notifications — {r1} receiver(s)");

long r2 = await sub.PublishAsync(
    RedisChannel.Literal("lab:events:order"), "Order #1001 paid");
Console.WriteLine($"  Published to lab:events:order — {r2} receiver(s)");

long r3 = await sub.PublishAsync(
    RedisChannel.Literal("lab:events:shipping"), "Order #1001 shipped");
Console.WriteLine($"  Published to lab:events:shipping — {r3} receiver(s)");

// Publish to a channel with no subscribers
long r4 = await sub.PublishAsync(
    RedisChannel.Literal("lab:no-listeners"), "This message is lost");
Console.WriteLine($"  Published to lab:no-listeners — {r4} receiver(s) (message lost!)");

// Give time for async delivery
await Task.Delay(500);

Console.WriteLine($"\nTotal messages received: {receivedMessages.Count}");

// Cleanup
await sub.UnsubscribeAllAsync();
Console.WriteLine("Unsubscribed from all channels\n");
```

### Step 1.3: Run and Observe

```bash
export REDIS_CONN="$REDIS_CONN"
dotnet run
```

**Expected output:**
```
Connected to Azure Cache for Redis

=== Pub/Sub Demo ===

Subscribed to 'lab:notifications'
Subscribed to 'lab:events:*' pattern

Publishing messages...
  Published to lab:notifications — 1 receiver(s)
  Received: [lab:notifications] Order #1001 created
  Published to lab:events:order — 1 receiver(s)
  Received (pattern): [lab:events:order] Order #1001 paid
  Published to lab:events:shipping — 1 receiver(s)
  Received (pattern): [lab:events:shipping] Order #1001 shipped
  Published to lab:no-listeners — 0 receiver(s) (message lost!)

Total messages received: 3
Unsubscribed from all channels
```

**Key observations:**
- `lab:notifications` matched the literal subscription (1 receiver)
- `lab:events:order` and `lab:events:shipping` matched the pattern subscription
- `lab:no-listeners` had 0 receivers — the message was lost permanently

---

## Lab 2: Redis Streams with Producer/Consumer

### Objective

Produce entries to a Redis Stream, consume them, and observe stream metadata.

### Step 2.1: Add Stream Producer/Consumer Code

Append to `Program.cs` (before `redis.Dispose()`, or replace the Pub/Sub section):

```csharp
// ===== Streams Demo =====
Console.WriteLine("=== Streams Demo ===\n");

IDatabase db = redis.GetDatabase();
string streamKey = "lab:events:orders";

// Produce entries
Console.WriteLine("Producing 5 order events...");
var entryIds = new List<RedisValue>();

for (int i = 1; i <= 5; i++)
{
    var entryId = await db.StreamAddAsync(streamKey, new NameValueEntry[]
    {
        new("action", i <= 3 ? "created" : "paid"),
        new("orderId", $"ORD-{1000 + i}"),
        new("amount", $"{(i * 25.00):F2}")
    });
    entryIds.Add(entryId);
    Console.WriteLine($"  Added entry {entryId}");
}

// Stream info
var info = await db.StreamInfoAsync(streamKey);
Console.WriteLine($"\nStream info:");
Console.WriteLine($"  Length: {info.Length}");
Console.WriteLine($"  First entry: {info.FirstEntry.Id}");
Console.WriteLine($"  Last entry: {info.LastEntry.Id}");

// Read all entries
Console.WriteLine("\nReading all entries (XRANGE):");
var allEntries = await db.StreamRangeAsync(streamKey);
foreach (var entry in allEntries)
{
    var fields = entry.Values.ToDictionary(v => v.Name.ToString(), v => v.Value.ToString());
    Console.WriteLine($"  {entry.Id}: action={fields["action"]} " +
                      $"orderId={fields["orderId"]} amount=${fields["amount"]}");
}

// Read with count limit
Console.WriteLine("\nReading last 2 entries (XREVRANGE):");
var lastTwo = await db.StreamRangeAsync(streamKey, "-", "+",
    count: 2, messageOrder: Order.Descending);
foreach (var entry in lastTwo)
    Console.WriteLine($"  {entry.Id}: orderId={entry["orderId"]}");

// Read from a specific position
Console.WriteLine($"\nReading from {entryIds[2]} onward:");
var fromId = await db.StreamRangeAsync(streamKey, entryIds[2], "+");
Console.WriteLine($"  Got {fromId.Length} entries");

// Stream length
long len = await db.StreamLengthAsync(streamKey);
Console.WriteLine($"\nStream length: {len}");

// Trim to last 3 entries
await db.StreamTrimAsync(streamKey, maxLength: 3, useApproximateMaxLength: true);
long lenAfterTrim = await db.StreamLengthAsync(streamKey);
Console.WriteLine($"After trim (MAXLEN ~ 3): {lenAfterTrim} entries remain");

// Cleanup
await db.KeyDeleteAsync(streamKey);
Console.WriteLine("\nStream deleted");
```

### Step 2.2: Run and Observe

```bash
dotnet run
```

**Expected output:**
```
=== Streams Demo ===

Producing 5 order events...
  Added entry 1713000000000-0
  Added entry 1713000000001-0
  Added entry 1713000000002-0
  Added entry 1713000000003-0
  Added entry 1713000000004-0

Stream info:
  Length: 5
  First entry: 1713000000000-0
  Last entry: 1713000000004-0

Reading all entries (XRANGE):
  1713000000000-0: action=created orderId=ORD-1001 amount=$25.00
  1713000000001-0: action=created orderId=ORD-1002 amount=$50.00
  1713000000002-0: action=created orderId=ORD-1003 amount=$75.00
  1713000000003-0: action=paid orderId=ORD-1004 amount=$100.00
  1713000000004-0: action=paid orderId=ORD-1005 amount=$125.00

Reading last 2 entries (XREVRANGE):
  1713000000004-0: orderId=ORD-1005
  1713000000003-0: orderId=ORD-1004

Reading from 1713000000002-0 onward:
  Got 3 entries

Stream length: 5
After trim (MAXLEN ~ 3): 3 entries remain

Stream deleted
```

---

## Lab 3: Consumer Groups

### Objective

Create a consumer group, distribute work across multiple consumers, handle acknowledgment, and reclaim abandoned messages.

### Step 3.1: Add Consumer Group Code

Append to `Program.cs`:

```csharp
// ===== Consumer Groups Demo =====
Console.WriteLine("\n=== Consumer Groups Demo ===\n");

string groupStream = "lab:events:tasks";
string groupName = "task-processors";

// Produce entries first
Console.WriteLine("Producing 6 task events...");
for (int i = 1; i <= 6; i++)
{
    await db.StreamAddAsync(groupStream, new NameValueEntry[]
    {
        new("task", $"task-{i}"),
        new("priority", i <= 2 ? "high" : "normal")
    });
}
Console.WriteLine($"  Stream length: {await db.StreamLengthAsync(groupStream)}");

// Create consumer group (read from beginning)
try
{
    await db.StreamCreateConsumerGroupAsync(groupStream, groupName, "0");
    Console.WriteLine($"\nCreated consumer group '{groupName}'");
}
catch (RedisServerException ex) when (ex.Message.Contains("BUSYGROUP"))
{
    Console.WriteLine($"\nConsumer group '{groupName}' already exists");
}

// Consumer 1 reads 3 entries
Console.WriteLine("\n--- Consumer-1 reads ---");
var consumer1Entries = await db.StreamReadGroupAsync(
    groupStream, groupName, "consumer-1", count: 3);
Console.WriteLine($"Consumer-1 received {consumer1Entries.Length} entries:");
foreach (var entry in consumer1Entries)
    Console.WriteLine($"  {entry.Id}: task={entry["task"]}");

// Consumer 2 reads 3 entries
Console.WriteLine("\n--- Consumer-2 reads ---");
var consumer2Entries = await db.StreamReadGroupAsync(
    groupStream, groupName, "consumer-2", count: 3);
Console.WriteLine($"Consumer-2 received {consumer2Entries.Length} entries:");
foreach (var entry in consumer2Entries)
    Console.WriteLine($"  {entry.Id}: task={entry["task"]}");

// Check pending entries before ack
var pendingBefore = await db.StreamPendingAsync(groupStream, groupName);
Console.WriteLine($"\nPending entries (before ack): {pendingBefore.PendingMessageCount}");

// Consumer 1 acknowledges all its entries
Console.WriteLine("\n--- Consumer-1 acknowledges ---");
foreach (var entry in consumer1Entries)
{
    await db.StreamAcknowledgeAsync(groupStream, groupName, entry.Id);
    Console.WriteLine($"  ACK'd {entry.Id}");
}

// Consumer 2 acknowledges only 2 of 3 (simulating partial processing)
Console.WriteLine("\n--- Consumer-2 acknowledges 2 of 3 ---");
await db.StreamAcknowledgeAsync(groupStream, groupName, consumer2Entries[0].Id);
Console.WriteLine($"  ACK'd {consumer2Entries[0].Id}");
await db.StreamAcknowledgeAsync(groupStream, groupName, consumer2Entries[1].Id);
Console.WriteLine($"  ACK'd {consumer2Entries[1].Id}");
Console.WriteLine($"  Skipped {consumer2Entries[2].Id} (simulating crash before ack)");

// Check pending after partial ack
var pendingAfter = await db.StreamPendingAsync(groupStream, groupName);
Console.WriteLine($"\nPending entries (after partial ack): {pendingAfter.PendingMessageCount}");

// Check pending details
var pendingDetails = await db.StreamPendingMessagesAsync(
    groupStream, groupName, count: 10, RedisValue.Null);
Console.WriteLine("Pending entry details:");
foreach (var p in pendingDetails)
{
    Console.WriteLine($"  ID={p.MessageId} Consumer={p.ConsumerName} " +
                      $"IdleMs={p.IdleTimeInMilliseconds} DeliveryCount={p.DeliveryCount}");
}

// Consumer 3 auto-claims the abandoned entry
Console.WriteLine("\n--- Consumer-3 auto-claims ---");
// Wait briefly so entries become "idle"
await Task.Delay(100);

var claimed = await db.StreamAutoClaimAsync(
    groupStream, groupName, "consumer-3",
    minIdleTimeInMs: 0, startId: "0");  // 0ms idle for demo purposes

Console.WriteLine($"Claimed {claimed.ClaimedEntries.Length} entries:");
foreach (var entry in claimed.ClaimedEntries)
{
    Console.WriteLine($"  {entry.Id}: task={entry["task"]}");
    await db.StreamAcknowledgeAsync(groupStream, groupName, entry.Id);
    Console.WriteLine($"  ACK'd {entry.Id}");
}

// Final pending check
var pendingFinal = await db.StreamPendingAsync(groupStream, groupName);
Console.WriteLine($"\nPending entries (final): {pendingFinal.PendingMessageCount}");

// Cleanup
await db.KeyDeleteAsync(groupStream);
Console.WriteLine("\nStream deleted");

redis.Dispose();
Console.WriteLine("\nDone.");
```

### Step 3.2: Run and Observe

```bash
dotnet run
```

**Expected output:**
```
=== Consumer Groups Demo ===

Producing 6 task events...
  Stream length: 6

Created consumer group 'task-processors'

--- Consumer-1 reads ---
Consumer-1 received 3 entries:
  1713000000000-0: task=task-1
  1713000000001-0: task=task-2
  1713000000002-0: task=task-3

--- Consumer-2 reads ---
Consumer-2 received 3 entries:
  1713000000003-0: task=task-4
  1713000000004-0: task=task-5
  1713000000005-0: task=task-6

Pending entries (before ack): 6

--- Consumer-1 acknowledges ---
  ACK'd 1713000000000-0
  ACK'd 1713000000001-0
  ACK'd 1713000000002-0

--- Consumer-2 acknowledges 2 of 3 ---
  ACK'd 1713000000003-0
  ACK'd 1713000000004-0
  Skipped 1713000000005-0 (simulating crash before ack)

Pending entries (after partial ack): 1
Pending entry details:
  ID=1713000000005-0 Consumer=consumer-2 IdleMs=5 DeliveryCount=1

--- Consumer-3 auto-claims ---
Claimed 1 entries:
  1713000000005-0: task=task-6
  ACK'd 1713000000005-0

Pending entries (final): 0

Stream deleted

Done.
```

**Key observations:**
- Consumer-1 and Consumer-2 each received 3 entries — work was distributed
- After Consumer-2 "crashed" without ACK'ing one entry, it stayed in the PEL
- Consumer-3 auto-claimed the abandoned entry and processed it
- Final pending count is 0 — all entries are accounted for

---

## Cleanup

```bash
# Return to parent directory
cd ..

# Delete the .NET project
rm -rf redis-messaging-lab

# Delete the entire resource group (if not reusing)
az group delete --name $RESOURCE_GROUP --yes --no-wait

echo "Cleanup initiated. Resource group deletion runs in the background."
```

---

## Lab Summary

| Lab | Key Skills Practiced |
|-----|---------------------|
| Lab 1 | Pub/Sub: subscribe, pattern subscribe, publish, observe fire-and-forget behavior |
| Lab 2 | Streams: XADD, XRANGE, XREVRANGE, StreamInfo, XTRIM, producer/consumer without groups |
| Lab 3 | Consumer groups: XGROUP CREATE, XREADGROUP, XACK, XPENDING, XAUTOCLAIM, work distribution |
