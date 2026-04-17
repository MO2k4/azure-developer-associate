# Cheat Sheet - Redis Data Operations

## Azure CLI — Managed Redis Management

```bash
# Create an Azure Cache for Redis (Standard tier)
az redis create \
  --resource-group myRG \
  --name myredis \
  --location eastus \
  --sku Standard \
  --vm-size C1 \
  --enable-non-ssl-port false

# List all Redis instances in a resource group
az redis list \
  --resource-group myRG --output table

# Show Redis instance details
az redis show \
  --resource-group myRG --name myredis

# Get access keys
az redis list-keys \
  --resource-group myRG --name myredis

# Regenerate a key (Primary or Secondary)
az redis regenerate-keys \
  --resource-group myRG --name myredis \
  --key-type Primary

# Update SKU (scale up)
az redis update \
  --resource-group myRG --name myredis \
  --sku Premium --vm-size P1

# Delete the Redis instance
az redis delete \
  --resource-group myRG --name myredis --yes
```

## Firewall and Networking

```bash
# Add a firewall rule
az redis firewall-rules create \
  --resource-group myRG --name myredis \
  --rule-name AllowMyIP \
  --start-ip 203.0.113.10 \
  --end-ip 203.0.113.10

# List firewall rules
az redis firewall-rules list \
  --resource-group myRG --name myredis --output table

# Enable private endpoint (Premium/Enterprise)
# Use az network private-endpoint create with Redis as the target
```

## Configuration and Persistence

```bash
# Set maxmemory policy
az redis update \
  --resource-group myRG --name myredis \
  --set "redisConfiguration.maxmemory-policy=allkeys-lru"

# Enable RDB persistence (Premium tier)
az redis update \
  --resource-group myRG --name myredis \
  --set "redisConfiguration.rdb-backup-enabled=true" \
        "redisConfiguration.rdb-backup-frequency=60" \
        "redisConfiguration.rdb-storage-connection-string=<storage-conn-string>"

# Enable AOF persistence (Premium tier)
az redis update \
  --resource-group myRG --name myredis \
  --set "redisConfiguration.aof-backup-enabled=true" \
        "redisConfiguration.aof-storage-connection-string-0=<storage-conn-string>"

# Reboot a Redis node
az redis force-reboot \
  --resource-group myRG --name myredis \
  --reboot-type PrimaryNode
```

## Redis CLI Commands — Data Types

### Strings

```bash
SET key "value"                    # Set a string
SET key "value" EX 3600            # Set with 1-hour TTL
GET key                            # Get value
MSET k1 "v1" k2 "v2"              # Set multiple
MGET k1 k2                        # Get multiple
INCR counter                      # Atomic increment
INCRBY counter 10                 # Increment by N
DECR counter                      # Atomic decrement
SETNX key "value"                 # Set only if not exists
```

### Hashes

```bash
HSET user:1 name "Alice" age 30   # Set fields
HGET user:1 name                  # Get one field
HGETALL user:1                    # Get all fields
HMGET user:1 name age             # Get multiple fields
HINCRBY user:1 age 1              # Increment numeric field
HDEL user:1 age                   # Delete a field
HEXISTS user:1 name               # Check field exists
HLEN user:1                       # Count fields
```

### Lists

```bash
LPUSH queue "item1"                # Push to head
RPUSH queue "item2"                # Push to tail
LPOP queue                        # Pop from head
RPOP queue                        # Pop from tail
LRANGE queue 0 -1                 # Get all elements
LLEN queue                        # Length
BRPOP queue 30                    # Blocking pop (30s timeout)
LINDEX queue 0                    # Element at index
```

### Sets

```bash
SADD tags "azure" "redis"         # Add members
SMEMBERS tags                     # All members
SISMEMBER tags "azure"            # Check membership
SCARD tags                        # Count members
SINTER tags1 tags2                # Intersection
SUNION tags1 tags2                # Union
SDIFF tags1 tags2                 # Difference
SREM tags "redis"                 # Remove member
```

### Sorted Sets

```bash
ZADD board 100 "alice" 200 "bob"  # Add with scores
ZRANGE board 0 -1 WITHSCORES     # Ascending order
ZREVRANGE board 0 2 WITHSCORES   # Top 3 descending
ZSCORE board "alice"              # Get score
ZRANK board "alice"               # Rank (ascending)
ZINCRBY board 50 "alice"          # Increment score
ZRANGEBYSCORE board 100 200       # Members in score range
ZREM board "alice"                # Remove member
ZCARD board                       # Count members
```

### Key Management

```bash
KEYS pattern                      # Find keys (NEVER in production)
SCAN 0 MATCH "user:*" COUNT 100  # Safe key iteration
EXISTS key                        # Check if key exists
DEL key                           # Delete a key
UNLINK key                        # Async delete (non-blocking)
TYPE key                          # Get key type
TTL key                           # TTL in seconds
PTTL key                          # TTL in milliseconds
EXPIRE key 3600                   # Set TTL (seconds)
PERSIST key                       # Remove TTL
RENAME key newkey                 # Rename a key
```

## C# StackExchange.Redis Snippets

```csharp
// NuGet: StackExchange.Redis, Microsoft.Azure.StackExchangeRedis

// --- Connection (singleton) ---
var redis = ConnectionMultiplexer.Connect(
    "myredis.redis.cache.windows.net:6380,password=key,ssl=True,abortConnect=False"
);
IDatabase db = redis.GetDatabase();

// --- Strings ---
await db.StringSetAsync("key", "value", TimeSpan.FromMinutes(30));
string val = await db.StringGetAsync("key");
long count = await db.StringIncrementAsync("counter");

// --- Hashes ---
await db.HashSetAsync("user:1", new HashEntry[] {
    new("name", "Alice"), new("age", "30")
});
string name = await db.HashGetAsync("user:1", "name");
HashEntry[] all = await db.HashGetAllAsync("user:1");

// --- Lists ---
await db.ListLeftPushAsync("queue", "item1");
string item = await db.ListRightPopAsync("queue");
RedisValue[] items = await db.ListRangeAsync("queue", 0, -1);

// --- Sets ---
await db.SetAddAsync("tags", "azure");
bool isMember = await db.SetContainsAsync("tags", "azure");
RedisValue[] members = await db.SetMembersAsync("tags");

// --- Sorted Sets ---
await db.SortedSetAddAsync("board", "alice", 100);
SortedSetEntry[] top3 = await db.SortedSetRangeByRankWithScoresAsync(
    "board", 0, 2, Order.Descending
);
double? score = await db.SortedSetScoreAsync("board", "alice");

// --- Key expiration ---
await db.KeyExpireAsync("key", TimeSpan.FromHours(1));
TimeSpan? ttl = await db.KeyTimeToLiveAsync("key");
bool exists = await db.KeyExistsAsync("key");
await db.KeyDeleteAsync("key");

// --- Transactions ---
var tran = db.CreateTransaction();
tran.AddCondition(Condition.StringEqual("key", "expected"));
_ = tran.StringSetAsync("key", "newvalue");
bool committed = await tran.ExecuteAsync();

// --- Batch (pipeline) ---
var batch = db.CreateBatch();
var t1 = batch.StringSetAsync("k1", "v1");
var t2 = batch.StringSetAsync("k2", "v2");
batch.Execute();
await Task.WhenAll(t1, t2);
```

---

## Important Defaults

### Azure Cache for Redis Defaults

| Setting | Default |
|---------|---------|
| TLS | Enabled (port 6380) |
| Non-SSL port (6379) | Disabled |
| Eviction policy | `volatile-lru` |
| Max databases | 16 (indexes 0-15) |
| Max connections (C0) | 256 |
| Max connections (C6) | 10,000 |
| Persistence | Disabled (Premium: configurable) |
| Clustering | Disabled (Premium: configurable) |

### StackExchange.Redis Defaults

| Setting | Default |
|---------|---------|
| `ssl` | `false` (set to `true` for Azure) |
| `abortConnect` | `true` (set to `false` for Azure) |
| `connectTimeout` | 5000 ms |
| `syncTimeout` | 5000 ms |
| `asyncTimeout` | 5000 ms |
| `connectRetry` | 3 |
| `defaultDatabase` | 0 |

### Connection String Format

```
myredis.redis.cache.windows.net:6380,password=<access-key>,ssl=True,abortConnect=False
```

---

## Common Exam Gotchas

### Connection Gotchas

1. **Port 6380 for TLS**, port 6379 for non-SSL (disabled by default on Azure).
2. **One `ConnectionMultiplexer` per app** — creating per-request connections is the #1 anti-pattern.
3. **Set `abortConnect=False`** — otherwise the app crashes if Redis is momentarily unreachable at startup.
4. **`IDatabase` is lightweight** — call `GetDatabase()` freely; it does not open a new connection.
5. **Entra ID auth requires `Microsoft.Azure.StackExchangeRedis`** NuGet package, not just `StackExchange.Redis`.

### Data Type Gotchas

1. **`KEYS` is O(N) and blocks** — never use in production. Use `SCAN` instead.
2. **Hashes are more memory-efficient than individual string keys** for related fields.
3. **List operations at head/tail are O(1)** but `LINDEX`/`LINSERT` in the middle are O(N).
4. **Sorted sets use O(log N)** for most operations — suitable for large leaderboards.
5. **`DEL` is synchronous and blocking for large keys** — use `UNLINK` for async deletion.

### Eviction and TTL Gotchas

1. **Default eviction is `volatile-lru`** — only evicts keys with a TTL set. Keys without TTL are never evicted.
2. **If all keys lack TTLs and policy is `volatile-*`**, Redis returns errors on OOM like `noeviction`.
3. **Expired keys are not deleted immediately** — removed lazily on access or during periodic sampling.
4. **`PERSIST` removes the TTL** — the key becomes permanent.

### Persistence Gotchas

1. **Basic and Standard tiers have NO persistence** — all data is in memory only.
2. **RDB persistence requires a storage account** (Premium tier) — the backup is stored externally.
3. **AOF provides better durability** than RDB but uses more storage and has higher write amplification.
4. **Reboot loses data** on Basic/Standard. On Premium with persistence enabled, data is restored from RDB/AOF.
5. **Clustering with persistence:** each shard maintains its own RDB/AOF files independently.
