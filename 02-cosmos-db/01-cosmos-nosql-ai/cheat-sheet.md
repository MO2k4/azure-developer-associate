# Azure Cosmos DB -- Cheat Sheet

## Consistency Level Comparison

| Level | Guarantees | Read RU Cost | Latency | Throughput | Multi-Region Writes |
|-------|-----------|-------------|---------|------------|-------------------|
| **Strong** | Linearizable (latest committed write) | 2x | Highest | Lowest | NOT supported |
| **Bounded Staleness** | Reads lag by at most K versions or T time | 2x | High | Low | Supported (strongest available) |
| **Session** (DEFAULT) | Read-your-own-writes within session | 1x | Medium | Medium | Supported |
| **Consistent Prefix** | No out-of-order reads; order preserved | 1x | Low | High | Supported |
| **Eventual** | No ordering guarantees; eventual convergence | 1x | Lowest | Highest | Supported |

**Bounded Staleness defaults**: K = 100,000 versions, T = 5 minutes

**Per-request override**: You can RELAX (weaken) but NEVER strengthen beyond account level.

---

## Resource Hierarchy

```
Account --> Database --> Container --> Items
                         |
                         +-> Stored Procedures, Triggers, UDFs
```

- Maximum item size: **2 MB**
- Maximum logical partition size: **20 GB**
- Maximum RU/s per physical partition: **10,000 RU/s**
- Maximum Cosmos DB accounts per subscription: **50** (can request increase)

---

## Partition Key Best Practices

| DO | DON'T |
|----|-------|
| Choose high-cardinality properties | Use low-cardinality values (status, boolean) |
| Align with most common query filters | Pick a property not used in WHERE clauses |
| Ensure even data distribution | Allow hot partitions (one key gets most traffic) |
| Consider synthetic keys for flexibility | Assume you can change it later (you cannot) |

**Point read** (id + partition key) = **most efficient operation** (~1 RU for 1 KB)

**Cross-partition query** = expensive fan-out; avoid when possible

---

## Request Unit (RU) Quick Reference

| Operation | Approximate Cost |
|-----------|-----------------|
| Point read (1 KB, Session/Eventual) | 1 RU |
| Point read (1 KB, Strong/Bounded) | 2 RU |
| Write (1 KB item) | ~5-6 RU |
| Query (single partition, 1 result) | ~3 RU |
| Cross-partition query | Higher (varies) |

**Check exact cost**: `response.RequestCharge` or `x-ms-request-charge` header

### Throughput Models

| Model | Min RU/s | Billing | Best For |
|-------|----------|---------|----------|
| **Provisioned (Manual)** | 400 RU/s | Per hour, regardless of usage | Steady workloads |
| **Autoscale** | 10% of max | Per hour, highest scaled value | Variable workloads |
| **Serverless** | 0 (pay per use) | Per RU consumed | Dev/test, sporadic |

Serverless: single region only, max 5,000 RU/s burst.

---

## Common SDK Patterns (.NET v3)

### Initialization
```csharp
// Singleton -- one per app lifetime
CosmosClient client = new CosmosClient(connectionString, new CosmosClientOptions
{
    ApplicationRegion = Regions.WestUS2,
    ConnectionMode = ConnectionMode.Direct  // Default, recommended
});
```

### CRUD Operations
```csharp
// Point read (cheapest)
var resp = await container.ReadItemAsync<T>(id, new PartitionKey(pk));

// Create
await container.CreateItemAsync(item, new PartitionKey(pk));

// Upsert (create or replace)
await container.UpsertItemAsync(item, new PartitionKey(pk));

// Replace (full item replacement)
await container.ReplaceItemAsync(item, id, new PartitionKey(pk));

// Patch (partial update)
await container.PatchItemAsync<T>(id, new PartitionKey(pk), patchOps);

// Delete
await container.DeleteItemAsync<T>(id, new PartitionKey(pk));
```

### Query Pattern
```csharp
var query = new QueryDefinition("SELECT * FROM c WHERE c.prop = @val")
    .WithParameter("@val", value);
using var iter = container.GetItemQueryIterator<T>(query);
while (iter.HasMoreResults)
{
    FeedResponse<T> page = await iter.ReadNextAsync();
    // process page items and page.RequestCharge
}
```

### Transactional Batch (single partition key only)
```csharp
var batch = container.CreateTransactionalBatch(new PartitionKey(pk))
    .CreateItem(item1)
    .ReplaceItem(id, item2)
    .DeleteItem(id3);
var result = await batch.ExecuteAsync();
// All succeed or all fail
```

---

## Change Feed Quick Reference

| Aspect | Detail |
|--------|--------|
| What is captured | Inserts and updates (NOT deletes by default) |
| Ordering | Guaranteed within a logical partition key |
| Cross-partition order | NOT guaranteed |
| Lease container partition key | Must be `/id` |
| Push model options | Azure Functions trigger, Change Feed Processor |
| Pull model | `GetChangeFeedIterator` -- manual control |
| Estimator | Monitors processing lag |
| Item delivery | Exactly once |

### Change Feed Processor Components
1. **Monitored container** -- the one being watched
2. **Lease container** -- stores checkpoints (partition key = `/id`)
3. **Host instance** -- compute running the processor
4. **Delegate** -- your handler function

---

## Server-Side Programming

| Feature | Language | Scope | Transaction | Notes |
|---------|----------|-------|-------------|-------|
| Stored Procedures | JavaScript | Single partition | Yes (ACID) | Use `getContext()` |
| Pre-Triggers | JavaScript | Single partition | Yes (same tx) | Must specify in request |
| Post-Triggers | JavaScript | Single partition | Yes (same tx) | Failure rolls back main op |
| UDFs | JavaScript | Query scope | N/A (read-only) | Extend SQL syntax |

**Triggers do NOT fire automatically** -- you must specify them in request options.

---

## Indexing Quick Reference

| Setting | Default | Notes |
|---------|---------|-------|
| Indexing mode | Consistent | Lazy is deprecated |
| Automatic indexing | true | All properties indexed |
| Include path `/*` | Yes | Everything included by default |
| Exclude `/_etag/?` | Common optimization | Saves write RUs |

**Composite indexes**: Required for multi-property ORDER BY queries.

**Indexing mode "none"**: Disables all indexing; only point reads work.

---

## Conflict Resolution

| Policy | How It Works | Default |
|--------|-------------|---------|
| Last Writer Wins (LWW) | Highest value on conflict resolution path wins | Yes (uses `_ts`) |
| Custom (stored procedure) | Merge procedure resolves conflicts | No |
| Manual (conflicts feed) | Conflicts stored for app to resolve | No |

---

## TTL (Time to Live)

| Container `DefaultTimeToLive` | Item `ttl` | Result |
|-------------------------------|-----------|--------|
| null (not set) | Any | TTL disabled, items live forever |
| -1 | Not set | TTL enabled, items live forever (no default) |
| -1 | 60 | Item expires in 60 seconds |
| 60 | Not set | Item expires in 60 seconds |
| 60 | -1 | Item NEVER expires (overrides container) |
| 60 | 30 | Item expires in 30 seconds (overrides container) |

---

## Exam Gotchas

1. **Session is the default consistency level** -- not Strong, not Eventual
2. **Strong consistency is NOT available with multi-region writes**
3. **Partition key cannot be changed** after container creation
4. **Triggers do NOT fire automatically** -- must be specified in request options
5. **Change feed does NOT capture deletes** -- use soft-delete pattern
6. **Change feed ordering is per partition key only** -- no global ordering
7. **Stored procedures run in a single partition** -- cannot span partitions
8. **Transactional batch is single partition only** -- all operations must share the same partition key
9. **Point reads (id + partition key) are the cheapest operation** -- use them when possible
10. **Lease container for change feed must have partition key `/id`**
11. **CosmosClient should be a singleton** -- one instance per application lifetime
12. **Strong and Bounded Staleness reads cost 2x RUs** -- others cost 1x
13. **Serverless accounts are single-region only** -- cannot enable global distribution
14. **Per-request consistency can only be relaxed (weakened), never strengthened** beyond account level
15. **Maximum item size is 2 MB** -- includes all properties and metadata
