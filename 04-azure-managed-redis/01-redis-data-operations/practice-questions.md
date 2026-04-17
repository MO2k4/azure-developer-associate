# Practice Questions - Redis Data Operations

## Question 1 - ConnectionMultiplexer Lifetime

Your ASP.NET Core application connects to Azure Cache for Redis using StackExchange.Redis. A developer creates a new `ConnectionMultiplexer` in every controller action method. Users report intermittent timeouts. What is the most likely cause?

- A) The Redis server is underpowered and needs a higher SKU
- B) Creating a new `ConnectionMultiplexer` per request exhausts the connection limit
- C) The `ssl` parameter is not set to `true`
- D) The application needs to use `IDatabase` instead of `ConnectionMultiplexer`

<details>
<summary>Answer</summary>

**B) Creating a new `ConnectionMultiplexer` per request exhausts the connection limit**

`ConnectionMultiplexer` is designed to be created once and reused as a singleton throughout the application lifetime. Each instance opens a TCP connection to Redis. Creating one per request quickly exhausts the connection limit (256 for C0, up to 10,000 for C6), causing timeouts for new connection attempts. The fix is to register `ConnectionMultiplexer` as a singleton in DI.

</details>

---

## Question 2 - Data Type Selection

You need to store user session data in Redis. Each session contains a user ID, display name, role, and last-activity timestamp. Your application frequently reads individual fields without needing the entire session. Which Redis data type is most appropriate?

- A) String (with JSON serialization)
- B) Hash
- C) List
- D) Sorted Set

<details>
<summary>Answer</summary>

**B) Hash**

Hashes allow storing multiple field-value pairs under a single key, with the ability to read or write individual fields using `HGET`/`HSET`. This avoids deserializing the entire object when only one field is needed. Strings with JSON serialization require reading and parsing the entire value for any field access. Lists are ordered sequences, not key-value structures. Sorted sets are for ranked data.

</details>

---

## Question 3 - Eviction Policy

Your Azure Cache for Redis instance stores two types of data: cached API responses (with 15-minute TTLs) and reference configuration data (no TTL). The cache is reaching its memory limit. You want Redis to evict only the cached API responses, never the configuration data. Which eviction policy should you use?

- A) `allkeys-lru`
- B) `allkeys-random`
- C) `volatile-lru`
- D) `noeviction`

<details>
<summary>Answer</summary>

**C) `volatile-lru`**

`volatile-lru` evicts the least recently used keys only from keys that have a TTL set. Since the API responses have a 15-minute TTL and the configuration data has no TTL, only the API responses are eligible for eviction. `allkeys-lru` would evict configuration data too. `noeviction` would return errors when memory is full. `allkeys-random` would randomly evict any key including configuration data.

</details>

---

## Question 4 - Persistence Configuration

Your company requires that Azure Cache for Redis survive a complete cluster failure with no more than 1 second of data loss. Which tier and persistence configuration meets this requirement?

- A) Standard tier with replication
- B) Premium tier with RDB snapshots every 60 seconds
- C) Premium tier with AOF persistence (`everysec` fsync)
- D) Basic tier with manual backups

<details>
<summary>Answer</summary>

**C) Premium tier with AOF persistence (`everysec` fsync)**

AOF with `everysec` fsync writes every operation to the append-only file and flushes to disk once per second, giving a maximum RPO of ~1 second. RDB snapshots at 60-second intervals would lose up to 60 seconds of data. Standard tier has replication for HA but no disk persistence — a full cluster failure loses all data. Basic tier has neither replication nor persistence.

</details>

---

## Question 5 - Cache-Aside Pattern

You implement the cache-aside pattern for product data. A user updates a product in the database. Minutes later, another user reads the product and sees stale data from the cache. What is the correct fix?

- A) Increase the Redis memory allocation
- B) Invalidate or update the cache entry when the product is written to the database
- C) Switch from `volatile-lru` to `allkeys-lru` eviction policy
- D) Reduce the `connectTimeout` on the StackExchange.Redis connection

<details>
<summary>Answer</summary>

**B) Invalidate or update the cache entry when the product is written to the database**

In the cache-aside pattern, the application is responsible for keeping the cache consistent with the database. When a write occurs, the application should either delete the cache key (so the next read triggers a fresh load) or update the cache with the new value. Eviction policies and connection timeouts do not address cache staleness. Memory allocation is unrelated to data consistency.

</details>

---

## Question 6 - Port Configuration

You deploy an ASP.NET Core app that connects to Azure Cache for Redis. The connection string uses port 6379. The app fails to connect. What is the most likely issue?

- A) Port 6379 requires authentication and no password was provided
- B) Port 6379 (non-SSL) is disabled by default on Azure Cache for Redis; use port 6380 with TLS
- C) Port 6379 is only available on the Enterprise tier
- D) The firewall is blocking all inbound connections

<details>
<summary>Answer</summary>

**B) Port 6379 (non-SSL) is disabled by default on Azure Cache for Redis; use port 6380 with TLS**

Azure Cache for Redis disables the non-SSL port (6379) by default for security. The TLS-enabled port is 6380. The connection string must specify port 6380 and set `ssl=True`. While firewalls could also block connections, the default port being disabled is the most likely cause given the port 6379 in the connection string.

</details>

---

## Question 7 - Sorted Set Use Case

You are building a real-time gaming leaderboard. You need to efficiently retrieve the top 10 players by score and quickly update any player's score. Which Redis data type and commands should you use?

- A) Hash with `HGETALL` and `HSET`
- B) List with `LRANGE` and `LINSERT`
- C) Sorted Set with `ZREVRANGE` and `ZINCRBY`
- D) String with JSON array and `SET`/`GET`

<details>
<summary>Answer</summary>

**C) Sorted Set with `ZREVRANGE` and `ZINCRBY`**

Sorted sets maintain members ordered by score, making `ZREVRANGE board 0 9 WITHSCORES` an O(log N + 10) operation to get the top 10. `ZINCRBY` updates a player's score in O(log N) while maintaining sort order. Hashes have no ordering. Lists would require manual sorting. Strings with JSON require serializing/deserializing the entire leaderboard for every update.

</details>

---

## Question 8 - Transaction Behavior

You execute the following StackExchange.Redis code. Another client modifies `account:1:balance` between the `AddCondition` check and `ExecuteAsync`. What happens?

```csharp
var tran = db.CreateTransaction();
tran.AddCondition(Condition.StringEqual("account:1:balance", "1000"));
_ = tran.StringSetAsync("account:1:balance", "500");
_ = tran.StringSetAsync("account:2:balance", "1500");
bool committed = await tran.ExecuteAsync();
```

- A) The transaction executes successfully; `committed` is `true`
- B) The transaction is aborted; `committed` is `false`; no keys are modified
- C) Only the first `StringSetAsync` executes
- D) A `RedisException` is thrown

<details>
<summary>Answer</summary>

**B) The transaction is aborted; `committed` is `false`; no keys are modified**

`AddCondition` uses Redis `WATCH` under the hood to implement optimistic locking. If the watched key (`account:1:balance`) is modified by another client before `EXEC` runs, the entire transaction is discarded. `ExecuteAsync` returns `false`, and neither SET command is applied. This is optimistic concurrency control — no exception is thrown; the caller checks the return value and retries if needed.

</details>

---

## Question 9 - Key Expiration Behavior

You set a key with `SET session:abc "data" EX 300`. After 300 seconds, you run `GET session:abc` and receive `nil`. However, Redis memory usage has not decreased. Why?

- A) The key was not actually deleted; `GET` is returning the wrong value
- B) Redis uses lazy deletion — the memory is reclaimed asynchronously after the key is accessed or during periodic cleanup
- C) The `EX` flag only hides the key but does not free memory
- D) You must call `DEL` explicitly to free memory after TTL expires

<details>
<summary>Answer</summary>

**B) Redis uses lazy deletion — the memory is reclaimed asynchronously after the key is accessed or during periodic cleanup**

Redis expires keys using a combination of lazy expiration (checked on access) and active expiration (periodic random sampling). When you ran `GET`, the key was detected as expired and returned `nil`. However, other expired keys that have not been accessed or sampled may still consume memory temporarily. The memory is reclaimed gradually during periodic cleanup cycles (10 times per second, sampling ~20 keys per cycle). This is normal behavior, not a bug.

</details>

---

## Question 10 - Service Tier Selection

Your application needs Azure Cache for Redis with the following requirements: data persistence (AOF), clustering with 3 shards, and VNet integration. Which is the minimum tier that meets all requirements?

- A) Standard
- B) Premium
- C) Enterprise
- D) Enterprise Flash

<details>
<summary>Answer</summary>

**B) Premium**

Premium tier supports all three requirements: AOF and RDB persistence, clustering with up to 10 shards, and VNet injection. Standard tier lacks persistence and clustering. Enterprise tier also meets these requirements but is more expensive and provides additional Redis modules (RediSearch, RedisJSON) that are not required here. Enterprise Flash is for large datasets on NVMe. Premium is the minimum tier.

</details>
