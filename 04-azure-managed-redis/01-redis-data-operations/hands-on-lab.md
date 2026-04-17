# Hands-On Labs - Redis Data Operations

## Prerequisites

- An active Azure subscription
- Azure CLI installed and configured (`az login`)
- .NET 8 SDK or later
- A terminal (bash or zsh)
- Optional: `redis-cli` for direct Redis commands

### Initial Setup

```bash
# Set variables used across all labs
RESOURCE_GROUP="ai200-redis-lab"
LOCATION="eastus"
REDIS_NAME="ai200redis$RANDOM"

# Create the resource group
az group create --name $RESOURCE_GROUP --location $LOCATION
```

**Expected output:**
```json
{
  "id": "/subscriptions/.../resourceGroups/ai200-redis-lab",
  "location": "eastus",
  "name": "ai200-redis-lab",
  "properties": {
    "provisioningState": "Succeeded"
  }
}
```

---

## Lab 1: Provision Azure Cache for Redis

### Objective

Create an Azure Cache for Redis instance, retrieve connection details, and verify connectivity.

### Step 1.1: Create the Redis Instance

```bash
az redis create \
  --resource-group $RESOURCE_GROUP \
  --name $REDIS_NAME \
  --location $LOCATION \
  --sku Standard \
  --vm-size C1 \
  --enable-non-ssl-port false
```

**Note:** Provisioning takes 15-20 minutes. Wait for `provisioningState: Succeeded`.

**Expected output (truncated):**
```json
{
  "hostName": "ai200redis12345.redis.cache.windows.net",
  "name": "ai200redis12345",
  "port": 6379,
  "provisioningState": "Succeeded",
  "sku": {
    "capacity": 1,
    "family": "C",
    "name": "Standard"
  },
  "sslPort": 6380
}
```

### Step 1.2: Retrieve Connection Details

```bash
# Get the hostname
REDIS_HOST=$(az redis show \
  --resource-group $RESOURCE_GROUP --name $REDIS_NAME \
  --query hostName --output tsv)
echo "Host: $REDIS_HOST"

# Get the primary access key
REDIS_KEY=$(az redis list-keys \
  --resource-group $RESOURCE_GROUP --name $REDIS_NAME \
  --query primaryKey --output tsv)
echo "Key retrieved (hidden for security)"

# Build the connection string
REDIS_CONN="$REDIS_HOST:6380,password=$REDIS_KEY,ssl=True,abortConnect=False"
echo "Connection string built"
```

### Step 1.3: Test with redis-cli (Optional)

```bash
# Connect via TLS using redis-cli
redis-cli -h $REDIS_HOST -p 6380 --tls -a $REDIS_KEY

# Once connected, test with PING
> PING
PONG

> SET test:hello "world"
OK

> GET test:hello
"world"

> DEL test:hello
(integer) 1
```

Type `quit` to exit redis-cli.

---

## Lab 2: C# Data Type Operations

### Objective

Create a .NET console app that connects to Azure Cache for Redis and performs operations on all five core data types.

### Step 2.1: Create the .NET Project

```bash
mkdir redis-data-lab && cd redis-data-lab
dotnet new console
dotnet add package StackExchange.Redis
```

### Step 2.2: Write the Application

Replace the contents of `Program.cs`:

```csharp
using StackExchange.Redis;

// Read connection string from environment variable
string connString = Environment.GetEnvironmentVariable("REDIS_CONN")
    ?? throw new InvalidOperationException("Set REDIS_CONN environment variable");

// Create a singleton ConnectionMultiplexer
ConnectionMultiplexer redis = ConnectionMultiplexer.Connect(connString);
IDatabase db = redis.GetDatabase();

Console.WriteLine("Connected to Azure Cache for Redis\n");

// --- Strings ---
Console.WriteLine("=== Strings ===");
await db.StringSetAsync("greeting", "Hello, Azure Redis!", TimeSpan.FromMinutes(5));
string greeting = (await db.StringGetAsync("greeting"))!;
Console.WriteLine($"  greeting = {greeting}");

await db.StringSetAsync("counter", "0");
long count = await db.StringIncrementAsync("counter", 10);
Console.WriteLine($"  counter after INCRBY 10 = {count}");

// --- Hashes ---
Console.WriteLine("\n=== Hashes ===");
await db.HashSetAsync("user:1001", new HashEntry[]
{
    new("name", "Alice"),
    new("email", "alice@example.com"),
    new("role", "admin"),
    new("loginCount", "0")
});

string userName = (await db.HashGetAsync("user:1001", "name"))!;
Console.WriteLine($"  user:1001 name = {userName}");

long loginCount = await db.HashIncrementAsync("user:1001", "loginCount");
Console.WriteLine($"  user:1001 loginCount after HINCRBY = {loginCount}");

HashEntry[] allFields = await db.HashGetAllAsync("user:1001");
Console.WriteLine($"  user:1001 has {allFields.Length} fields:");
foreach (var field in allFields)
    Console.WriteLine($"    {field.Name} = {field.Value}");

// --- Lists ---
Console.WriteLine("\n=== Lists ===");
await db.ListLeftPushAsync("queue:tasks", "Send welcome email");
await db.ListLeftPushAsync("queue:tasks", "Process payment");
await db.ListLeftPushAsync("queue:tasks", "Generate report");

long queueLen = await db.ListLengthAsync("queue:tasks");
Console.WriteLine($"  queue:tasks length = {queueLen}");

RedisValue[] allTasks = await db.ListRangeAsync("queue:tasks", 0, -1);
Console.WriteLine("  All tasks:");
foreach (var task in allTasks)
    Console.WriteLine($"    - {task}");

string nextTask = (await db.ListRightPopAsync("queue:tasks"))!;
Console.WriteLine($"  Popped (RPOP): {nextTask}");

// --- Sets ---
Console.WriteLine("\n=== Sets ===");
await db.SetAddAsync("tags:article:1", new RedisValue[] { "azure", "redis", "caching", "dotnet" });
await db.SetAddAsync("tags:article:2", new RedisValue[] { "azure", "cosmos", "nosql" });

RedisValue[] article1Tags = await db.SetMembersAsync("tags:article:1");
Console.WriteLine($"  tags:article:1 = {string.Join(", ", article1Tags)}");

bool hasRedis = await db.SetContainsAsync("tags:article:1", "redis");
Console.WriteLine($"  article:1 has 'redis' tag = {hasRedis}");

RedisValue[] commonTags = (await db.SetCombineAsync(SetOperation.Intersect,
    "tags:article:1", "tags:article:2"));
Console.WriteLine($"  Common tags = {string.Join(", ", commonTags)}");

// --- Sorted Sets ---
Console.WriteLine("\n=== Sorted Sets ===");
await db.SortedSetAddAsync("leaderboard", new SortedSetEntry[]
{
    new("alice", 250),
    new("bob", 180),
    new("charlie", 320),
    new("diana", 290),
    new("eve", 150)
});

SortedSetEntry[] top3 = await db.SortedSetRangeByRankWithScoresAsync(
    "leaderboard", 0, 2, Order.Descending);
Console.WriteLine("  Top 3 on leaderboard:");
for (int i = 0; i < top3.Length; i++)
    Console.WriteLine($"    #{i + 1} {top3[i].Element} — {top3[i].Score} pts");

await db.SortedSetIncrementAsync("leaderboard", "alice", 100);
double? aliceScore = await db.SortedSetScoreAsync("leaderboard", "alice");
Console.WriteLine($"  alice score after +100 = {aliceScore}");

long? aliceRank = await db.SortedSetRankAsync("leaderboard", "alice", Order.Descending);
Console.WriteLine($"  alice rank (descending) = #{aliceRank + 1}");

// --- Key expiration ---
Console.WriteLine("\n=== Key Expiration ===");
await db.StringSetAsync("temp:data", "expires soon", TimeSpan.FromSeconds(60));
TimeSpan? ttl = await db.KeyTimeToLiveAsync("temp:data");
Console.WriteLine($"  temp:data TTL = {ttl?.TotalSeconds}s");

// --- Cleanup lab keys ---
Console.WriteLine("\n=== Cleanup ===");
await db.KeyDeleteAsync(new RedisKey[]
{
    "greeting", "counter", "user:1001", "queue:tasks",
    "tags:article:1", "tags:article:2", "leaderboard", "temp:data"
});
Console.WriteLine("  Lab keys deleted");

redis.Dispose();
Console.WriteLine("\nDone.");
```

### Step 2.3: Run the Application

```bash
export REDIS_CONN="$REDIS_CONN"
dotnet run
```

**Expected output:**
```
Connected to Azure Cache for Redis

=== Strings ===
  greeting = Hello, Azure Redis!
  counter after INCRBY 10 = 10

=== Hashes ===
  user:1001 name = Alice
  user:1001 loginCount after HINCRBY = 1
  user:1001 has 4 fields:
    name = Alice
    email = alice@example.com
    role = admin
    loginCount = 1

=== Lists ===
  queue:tasks length = 3
  All tasks:
    - Generate report
    - Process payment
    - Send welcome email
  Popped (RPOP): Send welcome email

=== Sets ===
  tags:article:1 = azure, redis, caching, dotnet
  article:1 has 'redis' tag = True
  Common tags = azure

=== Sorted Sets ===
  Top 3 on leaderboard:
    #1 charlie — 320 pts
    #2 diana — 290 pts
    #3 alice — 250 pts
  alice score after +100 = 350
  alice rank (descending) = #1

=== Key Expiration ===
  temp:data TTL = 60s

=== Cleanup ===
  Lab keys deleted

Done.
```

---

## Lab 3: Cache-Aside Pattern

### Objective

Implement the cache-aside pattern in C# — check cache first, fall back to a simulated database, and populate the cache on miss.

### Step 3.1: Add to the Project

Create a new file `CacheAside.cs` in the same project:

```csharp
using System.Text.Json;
using StackExchange.Redis;

public record Product(string Id, string Name, decimal Price, string Category);

public class ProductService
{
    private readonly IDatabase _cache;
    private readonly TimeSpan _cacheTtl = TimeSpan.FromMinutes(15);

    // Simulated database
    private readonly Dictionary<string, Product> _database = new()
    {
        ["prod-001"] = new("prod-001", "Azure Certification Guide", 49.99m, "Books"),
        ["prod-002"] = new("prod-002", "Redis In Action", 39.99m, "Books"),
        ["prod-003"] = new("prod-003", "Cloud Architecture Poster", 19.99m, "Posters"),
    };

    public ProductService(IDatabase cache)
    {
        _cache = cache;
    }

    public async Task<Product?> GetProductAsync(string productId)
    {
        string cacheKey = $"cache:product:{productId}";

        // Step 1: Check the cache
        string? cached = await _cache.StringGetAsync(cacheKey);
        if (cached != null)
        {
            Console.WriteLine($"  CACHE HIT: {cacheKey}");
            return JsonSerializer.Deserialize<Product>(cached);
        }

        Console.WriteLine($"  CACHE MISS: {cacheKey}");

        // Step 2: Load from database
        if (!_database.TryGetValue(productId, out var product))
            return null;

        // Step 3: Populate the cache
        await _cache.StringSetAsync(
            cacheKey,
            JsonSerializer.Serialize(product),
            _cacheTtl
        );
        Console.WriteLine($"  CACHED: {cacheKey} (TTL={_cacheTtl.TotalMinutes}m)");

        return product;
    }

    public async Task UpdateProductAsync(Product product)
    {
        // Step 1: Update the database
        _database[product.Id] = product;
        Console.WriteLine($"  DB UPDATED: {product.Id}");

        // Step 2: Invalidate the cache
        string cacheKey = $"cache:product:{product.Id}";
        await _cache.KeyDeleteAsync(cacheKey);
        Console.WriteLine($"  CACHE INVALIDATED: {cacheKey}");
    }
}
```

### Step 3.2: Add a Runner

Add to the bottom of `Program.cs` (before `redis.Dispose()`), or create a separate program:

```csharp
// --- Cache-Aside Demo ---
Console.WriteLine("\n=== Cache-Aside Pattern ===");
var productService = new ProductService(db);

// First read: cache miss
Console.WriteLine("\nRead #1:");
var product = await productService.GetProductAsync("prod-001");
Console.WriteLine($"  Result: {product?.Name} — ${product?.Price}");

// Second read: cache hit
Console.WriteLine("\nRead #2:");
product = await productService.GetProductAsync("prod-001");
Console.WriteLine($"  Result: {product?.Name} — ${product?.Price}");

// Update: invalidates cache
Console.WriteLine("\nUpdate:");
await productService.UpdateProductAsync(
    new Product("prod-001", "Azure Certification Guide", 54.99m, "Books"));

// Third read: cache miss (repopulated)
Console.WriteLine("\nRead #3 (after update):");
product = await productService.GetProductAsync("prod-001");
Console.WriteLine($"  Result: {product?.Name} — ${product?.Price}");

// Cleanup
await db.KeyDeleteAsync("cache:product:prod-001");
```

### Step 3.3: Run and Observe

```bash
dotnet run
```

**Expected output (cache-aside section):**
```
=== Cache-Aside Pattern ===

Read #1:
  CACHE MISS: cache:product:prod-001
  CACHED: cache:product:prod-001 (TTL=15m)
  Result: Azure Certification Guide — $49.99

Read #2:
  CACHE HIT: cache:product:prod-001
  Result: Azure Certification Guide — $49.99

Update:
  DB UPDATED: prod-001
  CACHE INVALIDATED: cache:product:prod-001

Read #3 (after update):
  CACHE MISS: cache:product:prod-001
  CACHED: cache:product:prod-001 (TTL=15m)
  Result: Azure Certification Guide — $54.99
```

---

## Cleanup

```bash
# Return to parent directory
cd ..

# Delete the .NET project
rm -rf redis-data-lab

# Delete the entire resource group
az group delete --name $RESOURCE_GROUP --yes --no-wait

echo "Cleanup initiated. Resource group deletion runs in the background."
```

**Expected output:**
```
Cleanup initiated. Resource group deletion runs in the background.
```

---

## Lab Summary

| Lab | Key Skills Practiced |
|-----|---------------------|
| Lab 1 | Redis provisioning, access keys, redis-cli connectivity, TLS verification |
| Lab 2 | StackExchange.Redis: strings, hashes, lists, sets, sorted sets, key expiration |
| Lab 3 | Cache-aside pattern: cache miss/hit, database fallback, cache invalidation on write |
