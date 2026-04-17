// =============================================================================
// Redis Data Operations - C# StackExchange.Redis Examples
// NuGet: StackExchange.Redis, Microsoft.Azure.StackExchangeRedis, Azure.Identity
// =============================================================================

using System.Text.Json;
using StackExchange.Redis;


// =============================================================================
// Example 1: Connection — Singleton Pattern
// =============================================================================
public static class RedisConnection
{
    // ConnectionMultiplexer is thread-safe — create ONCE and reuse
    private static readonly Lazy<ConnectionMultiplexer> _instance = new(() =>
    {
        string connString = Environment.GetEnvironmentVariable("REDIS_CONN")
            ?? "myredis.redis.cache.windows.net:6380,password=key,ssl=True,abortConnect=False";

        return ConnectionMultiplexer.Connect(connString);
    });

    public static ConnectionMultiplexer Instance => _instance.Value;
    public static IDatabase Database => Instance.GetDatabase();
}


// =============================================================================
// Example 2: String Operations
// =============================================================================
public static class StringExamples
{
    public static async Task RunAsync()
    {
        IDatabase db = RedisConnection.Database;

        // SET with TTL
        await db.StringSetAsync("session:user42", "active", TimeSpan.FromMinutes(30));

        // GET
        string status = (await db.StringGetAsync("session:user42"))!;
        Console.WriteLine($"Session status: {status}");

        // Atomic counter
        await db.StringSetAsync("page:views", "0");
        long views = await db.StringIncrementAsync("page:views");
        Console.WriteLine($"Views after increment: {views}");

        views = await db.StringIncrementAsync("page:views", 99);
        Console.WriteLine($"Views after INCRBY 99: {views}");

        // SETNX — set only if not exists (distributed lock pattern)
        bool acquired = await db.StringSetAsync(
            "lock:resource1", "owner42",
            TimeSpan.FromSeconds(10),
            When.NotExists
        );
        Console.WriteLine($"Lock acquired: {acquired}");

        // MSET / MGET — multiple keys in one round-trip
        await db.StringSetAsync(new[]
        {
            new KeyValuePair<RedisKey, RedisValue>("config:theme", "dark"),
            new KeyValuePair<RedisKey, RedisValue>("config:lang", "en"),
            new KeyValuePair<RedisKey, RedisValue>("config:tz", "UTC"),
        });

        RedisValue[] configs = await db.StringGetAsync(
            new RedisKey[] { "config:theme", "config:lang", "config:tz" }
        );
        Console.WriteLine($"Theme={configs[0]}, Lang={configs[1]}, TZ={configs[2]}");

        // Cleanup
        await db.KeyDeleteAsync(new RedisKey[]
        {
            "session:user42", "page:views", "lock:resource1",
            "config:theme", "config:lang", "config:tz"
        });
    }
}


// =============================================================================
// Example 3: Hash Operations — User Profile
// =============================================================================
public static class HashExamples
{
    public static async Task RunAsync()
    {
        IDatabase db = RedisConnection.Database;

        // HSET — store a user profile as a hash
        await db.HashSetAsync("user:2001", new HashEntry[]
        {
            new("name", "Bob"),
            new("email", "bob@example.com"),
            new("role", "editor"),
            new("loginCount", "0"),
            new("lastSeen", DateTimeOffset.UtcNow.ToString("o")),
        });

        // HGET — read a single field
        string email = (await db.HashGetAsync("user:2001", "email"))!;
        Console.WriteLine($"Email: {email}");

        // HMGET — read multiple fields
        RedisValue[] fields = await db.HashGetAsync("user:2001",
            new RedisValue[] { "name", "role" });
        Console.WriteLine($"Name={fields[0]}, Role={fields[1]}");

        // HINCRBY — atomic field increment
        long logins = await db.HashIncrementAsync("user:2001", "loginCount");
        Console.WriteLine($"Login count: {logins}");

        // HGETALL — read all fields
        HashEntry[] all = await db.HashGetAllAsync("user:2001");
        Console.WriteLine("All fields:");
        foreach (var entry in all)
            Console.WriteLine($"  {entry.Name} = {entry.Value}");

        // HEXISTS — check if field exists
        bool hasEmail = await db.HashExistsAsync("user:2001", "email");
        Console.WriteLine($"Has email field: {hasEmail}");

        // HDEL — delete a field
        await db.HashDeleteAsync("user:2001", "lastSeen");

        // HLEN — count remaining fields
        long fieldCount = await db.HashLengthAsync("user:2001");
        Console.WriteLine($"Fields remaining: {fieldCount}");

        // Cleanup
        await db.KeyDeleteAsync("user:2001");
    }
}


// =============================================================================
// Example 4: List Operations — Task Queue
// =============================================================================
public static class ListExamples
{
    public static async Task RunAsync()
    {
        IDatabase db = RedisConnection.Database;

        // LPUSH — add tasks to the queue (head)
        await db.ListLeftPushAsync("queue:emails", new RedisValue[]
        {
            "welcome:user42",
            "invoice:order99",
            "reset:user17",
        });

        // LLEN — queue length
        long length = await db.ListLengthAsync("queue:emails");
        Console.WriteLine($"Queue length: {length}");

        // LRANGE — peek at all items without removing
        RedisValue[] items = await db.ListRangeAsync("queue:emails", 0, -1);
        Console.WriteLine("Queue contents:");
        foreach (var item in items)
            Console.WriteLine($"  {item}");

        // RPOP — process from the tail (FIFO when combined with LPUSH)
        string next = (await db.ListRightPopAsync("queue:emails"))!;
        Console.WriteLine($"Processing: {next}");

        // RPOPLPUSH equivalent — move from one list to another atomically
        // (process queue → in-progress list)
        await db.ListRightPopLeftPushAsync("queue:emails", "queue:processing");
        RedisValue[] processing = await db.ListRangeAsync("queue:processing", 0, -1);
        Console.WriteLine($"In processing: {string.Join(", ", processing)}");

        // Cleanup
        await db.KeyDeleteAsync(new RedisKey[] { "queue:emails", "queue:processing" });
    }
}


// =============================================================================
// Example 5: Set Operations — Tags and Membership
// =============================================================================
public static class SetExamples
{
    public static async Task RunAsync()
    {
        IDatabase db = RedisConnection.Database;

        // SADD — tag articles
        await db.SetAddAsync("tags:post:1",
            new RedisValue[] { "azure", "redis", "caching", "dotnet" });
        await db.SetAddAsync("tags:post:2",
            new RedisValue[] { "azure", "cosmos", "nosql", "dotnet" });

        // SMEMBERS — all tags for a post
        RedisValue[] tags = await db.SetMembersAsync("tags:post:1");
        Console.WriteLine($"Post 1 tags: {string.Join(", ", tags)}");

        // SISMEMBER — check membership
        bool hasRedis = await db.SetContainsAsync("tags:post:1", "redis");
        Console.WriteLine($"Post 1 has 'redis': {hasRedis}");

        // SCARD — count unique tags
        long tagCount = await db.SetLengthAsync("tags:post:1");
        Console.WriteLine($"Post 1 tag count: {tagCount}");

        // SINTER — common tags between posts
        RedisValue[] common = await db.SetCombineAsync(
            SetOperation.Intersect, "tags:post:1", "tags:post:2");
        Console.WriteLine($"Common tags: {string.Join(", ", common)}");

        // SUNION — all unique tags across posts
        RedisValue[] allTags = await db.SetCombineAsync(
            SetOperation.Union, "tags:post:1", "tags:post:2");
        Console.WriteLine($"All tags: {string.Join(", ", allTags)}");

        // SDIFF — tags in post 1 but not post 2
        RedisValue[] unique = await db.SetCombineAsync(
            SetOperation.Difference, "tags:post:1", "tags:post:2");
        Console.WriteLine($"Unique to post 1: {string.Join(", ", unique)}");

        // Cleanup
        await db.KeyDeleteAsync(new RedisKey[] { "tags:post:1", "tags:post:2" });
    }
}


// =============================================================================
// Example 6: Sorted Set Operations — Leaderboard
// =============================================================================
public static class SortedSetExamples
{
    public static async Task RunAsync()
    {
        IDatabase db = RedisConnection.Database;

        // ZADD — add players with scores
        await db.SortedSetAddAsync("leaderboard:weekly", new SortedSetEntry[]
        {
            new("alice", 1200),
            new("bob", 980),
            new("charlie", 1450),
            new("diana", 1100),
            new("eve", 1350),
        });

        // ZREVRANGE — top 3 players (highest score first)
        SortedSetEntry[] top3 = await db.SortedSetRangeByRankWithScoresAsync(
            "leaderboard:weekly", 0, 2, Order.Descending);
        Console.WriteLine("Top 3 players:");
        for (int i = 0; i < top3.Length; i++)
            Console.WriteLine($"  #{i + 1} {top3[i].Element} — {top3[i].Score} pts");

        // ZSCORE — get a player's score
        double? score = await db.SortedSetScoreAsync("leaderboard:weekly", "bob");
        Console.WriteLine($"Bob's score: {score}");

        // ZRANK — get rank (ascending, 0-based)
        long? rank = await db.SortedSetRankAsync("leaderboard:weekly", "bob");
        Console.WriteLine($"Bob's rank (ascending): {rank}");

        // ZREVRANK — get rank (descending, 0-based)
        long? descRank = await db.SortedSetRankAsync(
            "leaderboard:weekly", "bob", Order.Descending);
        Console.WriteLine($"Bob's rank (descending): #{descRank + 1}");

        // ZINCRBY — update score
        double newScore = await db.SortedSetIncrementAsync(
            "leaderboard:weekly", "bob", 500);
        Console.WriteLine($"Bob's new score after +500: {newScore}");

        // ZRANGEBYSCORE — players with score between 1000 and 1400
        SortedSetEntry[] midRange = await db.SortedSetRangeByScoreWithScoresAsync(
            "leaderboard:weekly", 1000, 1400);
        Console.WriteLine("Players scoring 1000-1400:");
        foreach (var entry in midRange)
            Console.WriteLine($"  {entry.Element} — {entry.Score}");

        // ZCARD — total players
        long total = await db.SortedSetLengthAsync("leaderboard:weekly");
        Console.WriteLine($"Total players: {total}");

        // Cleanup
        await db.KeyDeleteAsync("leaderboard:weekly");
    }
}


// =============================================================================
// Example 7: Transactions with Optimistic Locking
// =============================================================================
public static class TransactionExamples
{
    public static async Task RunAsync()
    {
        IDatabase db = RedisConnection.Database;

        // Setup: two bank accounts
        await db.StringSetAsync("account:A:balance", "1000");
        await db.StringSetAsync("account:B:balance", "500");

        // Transfer 200 from A to B using a transaction with a condition
        var tran = db.CreateTransaction();

        // Only proceed if account A still has the expected balance
        tran.AddCondition(Condition.StringEqual("account:A:balance", "1000"));

        _ = tran.StringSetAsync("account:A:balance", "800");
        _ = tran.StringSetAsync("account:B:balance", "700");

        bool committed = await tran.ExecuteAsync();
        Console.WriteLine($"Transfer committed: {committed}");

        string balA = (await db.StringGetAsync("account:A:balance"))!;
        string balB = (await db.StringGetAsync("account:B:balance"))!;
        Console.WriteLine($"Account A: {balA}, Account B: {balB}");

        // Attempt a second transfer — condition will fail (balance is no longer 1000)
        var tran2 = db.CreateTransaction();
        tran2.AddCondition(Condition.StringEqual("account:A:balance", "1000"));
        _ = tran2.StringSetAsync("account:A:balance", "600");
        _ = tran2.StringSetAsync("account:B:balance", "900");

        bool committed2 = await tran2.ExecuteAsync();
        Console.WriteLine($"Second transfer committed: {committed2}"); // false

        // Cleanup
        await db.KeyDeleteAsync(new RedisKey[] { "account:A:balance", "account:B:balance" });
    }
}


// =============================================================================
// Example 8: Batch (Pipeline) for Performance
// =============================================================================
public static class BatchExamples
{
    public static async Task RunAsync()
    {
        IDatabase db = RedisConnection.Database;

        // Send multiple commands without waiting for individual responses
        var batch = db.CreateBatch();

        var tasks = new List<Task>();
        for (int i = 0; i < 100; i++)
        {
            tasks.Add(batch.StringSetAsync($"batch:key:{i}", $"value-{i}",
                TimeSpan.FromMinutes(1)));
        }

        // Execute sends all commands in one round-trip
        batch.Execute();
        await Task.WhenAll(tasks);
        Console.WriteLine("Batch: wrote 100 keys in a single pipeline");

        // Read them back in a batch
        var getBatch = db.CreateBatch();
        var getTasks = new Task<RedisValue>[100];
        for (int i = 0; i < 100; i++)
        {
            getTasks[i] = getBatch.StringGetAsync($"batch:key:{i}");
        }
        getBatch.Execute();
        await Task.WhenAll(getTasks);

        Console.WriteLine($"Batch: read 100 keys, first={getTasks[0].Result}, last={getTasks[99].Result}");

        // Cleanup
        var delBatch = db.CreateBatch();
        var delTasks = new List<Task>();
        for (int i = 0; i < 100; i++)
            delTasks.Add(delBatch.KeyDeleteAsync($"batch:key:{i}"));
        delBatch.Execute();
        await Task.WhenAll(delTasks);
    }
}


// =============================================================================
// Example 9: Entra ID Authentication
// =============================================================================
public static class EntraIdExamples
{
    public static async Task RunAsync()
    {
        // Requires NuGet: Microsoft.Azure.StackExchangeRedis, Azure.Identity
        // using Azure.Identity;
        //
        // var credential = new DefaultAzureCredential();
        // var configOptions = await ConfigurationOptions.Parse(
        //     "myredis.redis.cache.windows.net:6380"
        // ).ConfigureForAzureWithTokenCredentialAsync(credential);
        //
        // configOptions.Ssl = true;
        // configOptions.AbortOnConnectFail = false;
        //
        // var redis = await ConnectionMultiplexer.ConnectAsync(configOptions);
        // IDatabase db = redis.GetDatabase();
        //
        // await db.StringSetAsync("entra:test", "authenticated");
        // string value = (await db.StringGetAsync("entra:test"))!;
        // Console.WriteLine($"Entra ID auth value: {value}");
        //
        // redis.Dispose();

        Console.WriteLine("Entra ID example commented out — requires Azure credentials.");
        Console.WriteLine("Uncomment and set up DefaultAzureCredential to run.");
        await Task.CompletedTask;
    }
}


// =============================================================================
// Example 10: JSON Caching with Serialization
// =============================================================================
public static class JsonCachingExamples
{
    public record Product(string Id, string Name, decimal Price, string Category);

    public static async Task RunAsync()
    {
        IDatabase db = RedisConnection.Database;

        // Serialize an object to JSON and cache it
        var product = new Product("prod-42", "Redis In Action", 39.99m, "Books");
        string json = JsonSerializer.Serialize(product);
        await db.StringSetAsync($"cache:product:{product.Id}", json,
            TimeSpan.FromMinutes(15));

        // Read it back
        string cached = (await db.StringGetAsync($"cache:product:{product.Id}"))!;
        var deserialized = JsonSerializer.Deserialize<Product>(cached);
        Console.WriteLine($"Cached product: {deserialized?.Name} — ${deserialized?.Price}");

        // Compare with hash-based storage (partial reads)
        await db.HashSetAsync($"hash:product:{product.Id}", new HashEntry[]
        {
            new("name", product.Name),
            new("price", product.Price.ToString()),
            new("category", product.Category),
        });

        // Read only the price field — no deserialization needed
        string price = (await db.HashGetAsync($"hash:product:{product.Id}", "price"))!;
        Console.WriteLine($"Price from hash (single field): ${price}");

        // Cleanup
        await db.KeyDeleteAsync(new RedisKey[]
        {
            $"cache:product:{product.Id}", $"hash:product:{product.Id}"
        });
    }
}


// =============================================================================
// Main — Run All Examples
// =============================================================================
public static class Program
{
    public static async Task Main()
    {
        Console.WriteLine("=== Example 1: Connection ===");
        Console.WriteLine($"Connected: {RedisConnection.Instance.IsConnected}");

        Console.WriteLine("\n=== Example 2: Strings ===");
        await StringExamples.RunAsync();

        Console.WriteLine("\n=== Example 3: Hashes ===");
        await HashExamples.RunAsync();

        Console.WriteLine("\n=== Example 4: Lists ===");
        await ListExamples.RunAsync();

        Console.WriteLine("\n=== Example 5: Sets ===");
        await SetExamples.RunAsync();

        Console.WriteLine("\n=== Example 6: Sorted Sets ===");
        await SortedSetExamples.RunAsync();

        Console.WriteLine("\n=== Example 7: Transactions ===");
        await TransactionExamples.RunAsync();

        Console.WriteLine("\n=== Example 8: Batch/Pipeline ===");
        await BatchExamples.RunAsync();

        // Uncomment to run Entra ID example (requires Azure credentials)
        // Console.WriteLine("\n=== Example 9: Entra ID Auth ===");
        // await EntraIdExamples.RunAsync();

        Console.WriteLine("\n=== Example 10: JSON Caching ===");
        await JsonCachingExamples.RunAsync();

        RedisConnection.Instance.Dispose();
        Console.WriteLine("\nAll examples complete.");
    }
}
