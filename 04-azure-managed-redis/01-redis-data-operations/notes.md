# Redis Data Operations - Study Notes

## 1. Azure Managed Redis Overview

### What is Azure Managed Redis?

Azure Managed Redis (formerly Azure Cache for Redis) is a fully managed, in-memory data store based on Redis. It provides sub-millisecond latency for caching, session management, real-time analytics, and messaging workloads. The service runs Redis Enterprise under the hood and is available in multiple tiers.

### Service Tiers

| Tier | Engine | Use Case | Clustering | Max Memory |
|------|--------|----------|------------|------------|
| **Basic** | OSS Redis | Dev/test | No | 53 GB |
| **Standard** | OSS Redis | Production (replicated) | No | 53 GB |
| **Premium** | OSS Redis | Enterprise-grade with persistence | Yes | 120 GB per shard |
| **Enterprise** | Redis Enterprise | High performance, RediSearch, RedisJSON | Yes | 2 TB |
| **Enterprise Flash** | Redis Enterprise | Large datasets on NVMe | Yes | 4.5 TB |

**Exam tip:** Basic tier has no SLA and no replication — never use it for production. Standard provides a replicated primary/replica pair with a 99.9% SLA. Premium adds clustering, persistence, and VNet support. Enterprise tiers add Redis modules (RediSearch, RedisJSON, RedisBloom, RedisTimeSeries).

### Clustering

- Premium tier supports up to 10 shards (partitions)
- Enterprise tier supports up to 2 shards per node, multiple nodes
- Data is automatically distributed across shards using hash slots (16,384 total)
- StackExchange.Redis handles cluster routing transparently

**Exam tip:** Clustering is only available on Premium and Enterprise tiers. Basic and Standard are single-node (or primary/replica pair for Standard).

---

## 2. Core Redis Data Types

### Strings

The simplest Redis data type. Strings can hold text, integers, floating-point numbers, or binary data (up to 512 MB).

```
SET user:1:name "Alice"          -- store a string
GET user:1:name                  -- retrieve: "Alice"
INCR page:views                  -- atomic increment (returns new value)
INCRBY page:views 10             -- increment by 10
APPEND user:1:name " Smith"      -- append: "Alice Smith"
MSET k1 "v1" k2 "v2" k3 "v3"   -- set multiple keys atomically
MGET k1 k2 k3                   -- get multiple keys
```

**Use for:** Simple key-value caching, counters, rate limiting, storing serialized objects.

### Hashes

Maps of field-value pairs. Think of them as a lightweight row or document — ideal for representing objects.

```
HSET user:1 name "Alice" email "alice@example.com" age 30
HGET user:1 name                 -- "Alice"
HGETALL user:1                   -- all fields and values
HMGET user:1 name email          -- multiple fields
HINCRBY user:1 age 1             -- increment a numeric field
HDEL user:1 email                -- delete a field
HLEN user:1                      -- number of fields
HEXISTS user:1 email             -- check if field exists (0 or 1)
```

**Use for:** User profiles, session data, object caching where you need partial reads/writes.

**Exam tip:** Hashes are more memory-efficient than storing each field as a separate string key. For objects with many fields, always prefer a hash over multiple string keys.

### Lists

Ordered sequences of strings. Implemented as linked lists, providing O(1) push/pop at both ends.

```
LPUSH queue:tasks "task1"        -- push to head
RPUSH queue:tasks "task2"        -- push to tail
LPOP queue:tasks                 -- pop from head: "task1"
RPOP queue:tasks                 -- pop from tail: "task2"
LRANGE queue:tasks 0 -1          -- get all elements
LLEN queue:tasks                 -- length
LINDEX queue:tasks 0             -- element at index 0
BRPOP queue:tasks 30             -- blocking pop (wait up to 30s)
```

**Use for:** Message queues, activity feeds, most-recent-items lists.

**Exam tip:** BRPOP/BLPOP are blocking variants that wait for an element — this is the basis for simple queue patterns. LRANGE with indexes is O(N) for the range, not O(1).

### Sets

Unordered collections of unique strings. Support set operations (union, intersection, difference).

```
SADD tags:article:1 "azure" "redis" "caching"
SMEMBERS tags:article:1          -- all members
SISMEMBER tags:article:1 "azure" -- check membership (0 or 1)
SCARD tags:article:1             -- cardinality (count)
SINTER tags:article:1 tags:article:2  -- intersection
SUNION tags:article:1 tags:article:2  -- union
SDIFF tags:article:1 tags:article:2   -- difference
SREM tags:article:1 "caching"   -- remove a member
```

**Use for:** Tags, unique visitors, social graph (followers/following), deduplication.

### Sorted Sets

Like sets, but each member has a numeric score. Members are ordered by score. Ideal for leaderboards and ranking.

```
ZADD leaderboard 100 "alice" 200 "bob" 150 "charlie"
ZRANGE leaderboard 0 -1 WITHSCORES    -- ascending by score
ZREVRANGE leaderboard 0 2 WITHSCORES  -- top 3 descending
ZRANK leaderboard "alice"              -- rank (0-based, ascending)
ZREVRANK leaderboard "alice"           -- rank (0-based, descending)
ZSCORE leaderboard "alice"             -- score of member
ZINCRBY leaderboard 50 "alice"         -- increment score
ZRANGEBYSCORE leaderboard 100 200      -- members with score 100-200
ZREM leaderboard "charlie"             -- remove member
ZCARD leaderboard                      -- count of members
```

**Use for:** Leaderboards, priority queues, time-series indexes, rate limiting with sliding windows.

**Exam tip:** Sorted sets use a skip list internally, giving O(log N) for add/remove/lookup. This is the go-to data type for any ranking or scoring scenario on the exam.

---

## 3. Key Expiration and TTL

### Setting Expiration

```
SET session:abc "data" EX 3600        -- expire in 3600 seconds
SET session:abc "data" PX 60000       -- expire in 60000 milliseconds
EXPIRE session:abc 3600               -- set TTL on existing key
PEXPIRE session:abc 60000             -- millisecond precision
EXPIREAT session:abc 1735689600       -- expire at Unix timestamp
TTL session:abc                       -- remaining TTL in seconds (-1 = no expiry, -2 = key gone)
PTTL session:abc                      -- remaining TTL in milliseconds
PERSIST session:abc                   -- remove expiration (make permanent)
```

### How Expiration Works Internally

Redis uses two strategies to remove expired keys:

1. **Lazy expiration:** When a key is accessed, Redis checks if it has expired. If so, it deletes it and returns nil.
2. **Active expiration:** Redis periodically samples random keys with TTLs and deletes those that have expired (~10 keys per cycle, 10 times per second).

**Exam tip:** Expired keys are not guaranteed to be removed immediately. They are removed lazily on access or during periodic cleanup. This means memory usage may temporarily exceed expectations if many keys expire at once but are not accessed.

---

## 4. Eviction Policies

When Redis reaches its `maxmemory` limit, it applies an eviction policy to make room for new writes.

| Policy | Behavior |
|--------|----------|
| **noeviction** | Return errors for write commands; reads still work |
| **allkeys-lru** | Evict least recently used keys from all keys |
| **allkeys-lfu** | Evict least frequently used keys from all keys |
| **allkeys-random** | Evict random keys from all keys |
| **volatile-lru** | Evict LRU keys only from keys with TTL set |
| **volatile-lfu** | Evict LFU keys only from keys with TTL set |
| **volatile-random** | Evict random keys only from keys with TTL set |
| **volatile-ttl** | Evict keys with the shortest TTL first |

**Exam tip:** The default eviction policy for Azure Managed Redis is `volatile-lru`. For pure caching workloads where all keys should be evictable, use `allkeys-lru`. If your cache mixes permanent keys (reference data) with TTL keys (session data), use `volatile-lru` to protect permanent keys. `noeviction` causes write errors when memory is full — use it only when data loss is unacceptable and you can guarantee memory sufficiency.

### Choosing an Eviction Policy

| Scenario | Recommended Policy |
|----------|--------------------|
| General-purpose cache | `allkeys-lru` |
| Mix of cached and permanent data | `volatile-lru` |
| All keys have TTL, evict soonest-expiring first | `volatile-ttl` |
| Data must never be evicted | `noeviction` |
| Access patterns are unpredictable | `allkeys-lfu` |

---

## 5. Persistence

### RDB (Redis Database Snapshots)

RDB creates point-in-time snapshots of the dataset at configured intervals.

- **How:** Redis forks a child process that writes the dataset to a `.rdb` file
- **Pro:** Compact files, fast restarts, minimal performance impact during normal operation
- **Con:** Data loss between snapshots (RPO = snapshot interval)
- **Default intervals:** `save 900 1` (900s if >= 1 key changed), `save 300 10`, `save 60 10000`

### AOF (Append-Only File)

AOF logs every write operation, replaying them on restart to reconstruct the dataset.

| fsync Policy | Behavior | Durability | Performance |
|--------------|----------|------------|-------------|
| `always` | fsync after every write | No data loss | Slowest |
| `everysec` | fsync once per second | Up to 1 second of data loss | Good balance |
| `no` | Let OS handle fsync | Up to 30 seconds of data loss | Fastest |

**Exam tip:** AOF with `everysec` is the recommended persistence mode for most production workloads — it provides near-zero data loss with minimal performance impact. RDB is suitable for disaster recovery backups where some data loss is acceptable.

### Persistence in Azure Managed Redis

| Tier | RDB | AOF | Notes |
|------|-----|-----|-------|
| Basic | No | No | No persistence at all |
| Standard | No | No | Replica provides HA, but no disk persistence |
| Premium | Yes | Yes | Configurable in portal; stored on managed disk |
| Enterprise | Yes | Yes | AOF every second or every write |
| Enterprise Flash | Yes | Yes | Data on NVMe; persistence to separate storage |

**Exam tip:** Only Premium and Enterprise tiers support data persistence. Basic and Standard rely solely on in-memory replication (Standard) or nothing (Basic). If the exam asks about preventing data loss during a full cluster failure, persistence must be enabled on Premium or higher.

---

## 6. Connection Management with StackExchange.Redis

### ConnectionMultiplexer

StackExchange.Redis uses a single `ConnectionMultiplexer` instance that multiplexes commands across a shared TCP connection. This is fundamentally different from database drivers that use connection pools.

```csharp
// Create once and reuse throughout the application lifetime
ConnectionMultiplexer redis = ConnectionMultiplexer.Connect(
    "myredis.redis.cache.windows.net:6380,password=accesskey,ssl=True,abortConnect=False"
);

// Get a database reference (lightweight, no new connection)
IDatabase db = redis.GetDatabase();
```

**Key rules:**
1. **Create one `ConnectionMultiplexer` per application** — it is thread-safe and designed to be shared
2. **Never create per-request connections** — this exhausts connections and defeats multiplexing
3. **Set `abortConnect=False`** — allows the client to retry connections in the background instead of throwing on startup
4. **Store as a singleton** — use dependency injection or a static field

**Exam tip:** The most common StackExchange.Redis mistake on the exam is creating a new `ConnectionMultiplexer` per request. Always reuse a single instance. The `IDatabase` object returned by `GetDatabase()` is also lightweight and can be obtained on every call without concern.

### Connection String Parameters

| Parameter | Default | Description |
|-----------|---------|-------------|
| `ssl` | `false` | Enable TLS (required for Azure) |
| `abortConnect` | `true` | If `true`, throws on initial connection failure |
| `connectTimeout` | `5000` | Milliseconds to wait for connection |
| `syncTimeout` | `5000` | Milliseconds to wait for sync operations |
| `asyncTimeout` | `5000` | Milliseconds to wait for async operations |
| `connectRetry` | `3` | Number of connection retry attempts |
| `defaultDatabase` | `0` | Default database index (0-15) |
| `allowAdmin` | `false` | Enable admin commands (FLUSHDB, CONFIG) |

### Microsoft Entra ID Authentication

```csharp
using Azure.Identity;
using StackExchange.Redis;

var credential = new DefaultAzureCredential();
var configOptions = await ConfigurationOptions.Parse(
    "myredis.redis.cache.windows.net:6380"
).ConfigureForAzureWithTokenCredentialAsync(credential);

configOptions.Ssl = true;
configOptions.AbortOnConnectFail = false;

var redis = await ConnectionMultiplexer.ConnectAsync(configOptions);
```

**Exam tip:** Entra ID authentication uses `ConfigureForAzureWithTokenCredentialAsync` — this is specific to the `Microsoft.Azure.StackExchangeRedis` NuGet package, not the base `StackExchange.Redis` package.

---

## 7. Caching Patterns

### Cache-Aside (Lazy Loading)

The application manages the cache explicitly. On read: check cache, if miss, read from database, write to cache. On write: update database, invalidate/update cache.

```csharp
public async Task<Product> GetProductAsync(string productId)
{
    string cacheKey = $"product:{productId}";
    string cached = await db.StringGetAsync(cacheKey);

    if (cached != null)
        return JsonSerializer.Deserialize<Product>(cached);

    // Cache miss — load from database
    Product product = await _dbContext.Products.FindAsync(productId);

    if (product != null)
    {
        await db.StringSetAsync(
            cacheKey,
            JsonSerializer.Serialize(product),
            TimeSpan.FromMinutes(30)
        );
    }

    return product;
}
```

**Exam tip:** Cache-aside is the most commonly tested pattern. It only caches data that is actually requested (lazy). The main risk is stale data — mitigate with short TTLs or explicit invalidation on writes.

### Write-Through

Writes go to both the cache and the database simultaneously. Ensures cache is always up to date but adds write latency.

### Write-Behind (Write-Back)

Writes go to the cache immediately and are asynchronously flushed to the database. Lower write latency but risks data loss if the cache fails before flushing.

**Exam tip:** Write-behind is not natively supported by Redis. If the exam describes this pattern, the application must implement the async flush logic (e.g., using a background worker reading from a Redis list/stream).

---

## 8. Transactions and Pipelining

### Transactions (MULTI/EXEC)

Redis transactions group commands for atomic execution. All commands between MULTI and EXEC run without interleaving from other clients.

```
MULTI
SET account:1:balance 500
SET account:2:balance 1500
EXEC
```

In StackExchange.Redis, transactions use `ITransaction`:

```csharp
var tran = db.CreateTransaction();
tran.AddCondition(Condition.StringEqual("account:1:balance", "1000"));
_ = tran.StringSetAsync("account:1:balance", "500");
_ = tran.StringSetAsync("account:2:balance", "1500");
bool committed = await tran.ExecuteAsync(); // true if condition was met
```

**Exam tip:** Redis transactions are atomic but NOT isolated in the ACID sense — other clients can read intermediate state between MULTI and EXEC. Use `WATCH` (or `AddCondition` in StackExchange.Redis) for optimistic locking.

### Pipelining

Pipelining sends multiple commands without waiting for individual responses, reducing round-trip latency.

```csharp
var batch = db.CreateBatch();
var task1 = batch.StringSetAsync("key1", "value1");
var task2 = batch.StringSetAsync("key2", "value2");
var task3 = batch.StringGetAsync("key1");
batch.Execute();
await Task.WhenAll(task1, task2, task3);
string result = (await task3); // "value1"
```

**Exam tip:** Pipelining is not atomic (unlike transactions). Commands in a pipeline can interleave with other clients' commands. Use pipelines for performance; use transactions for atomicity.

---

## 9. Key Naming Conventions

Redis has a flat key space with no built-in namespacing. Use colon-delimited naming:

```
user:1001:profile          -- hash for user profile
user:1001:sessions         -- set of session IDs
session:abc123             -- hash for session data
cache:product:42           -- cached product
queue:emails               -- list used as email queue
leaderboard:daily          -- sorted set for daily leaderboard
```

**Rules:**
- Use colons (`:`) as separators
- Start with the entity type
- Include the ID
- End with the sub-resource
- Keep keys short but readable (keys consume memory)
