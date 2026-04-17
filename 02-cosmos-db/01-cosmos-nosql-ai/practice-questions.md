# Practice Questions -- Azure Cosmos DB

## Question 1: Consistency Levels

Your company is deploying a globally distributed application with Azure Cosmos DB configured for multi-region writes. The application requires the strongest possible consistency level. Which consistency level should you configure?

A. Strong
B. Bounded Staleness
C. Session
D. Consistent Prefix

<details>
<summary>Answer</summary>

**B. Bounded Staleness**

Strong consistency is **not available** when multi-region writes are enabled. Bounded Staleness is the strongest consistency level available for multi-region write configurations. It guarantees that reads lag behind writes by at most K versions or T time interval.

</details>

---

## Question 2: Default Consistency

You create a new Azure Cosmos DB account using default settings. A developer asks what consistency level is applied to read operations. What should you tell them?

A. Strong
B. Bounded Staleness
C. Session
D. Eventual

<details>
<summary>Answer</summary>

**C. Session**

The default consistency level for a new Azure Cosmos DB account is **Session**. Session consistency provides read-your-own-writes, monotonic reads, and monotonic writes within a single client session. It offers the best balance between consistency and performance for most applications.

</details>

---

## Question 3: Partition Key Selection

You are designing a Cosmos DB container to store order data for an e-commerce application. The application has millions of customers and each customer places several orders per year. Most queries filter by customer. Which partition key should you choose?

A. `/orderId`
B. `/orderDate`
C. `/customerId`
D. `/status`

<details>
<summary>Answer</summary>

**C. `/customerId`**

A good partition key should have high cardinality, distribute data evenly, and align with common query patterns. `/customerId` has high cardinality (millions of customers), distributes data relatively evenly, and most queries filter by customer, avoiding cross-partition queries.

- `/orderId` has high cardinality but would make customer-based queries cross-partition.
- `/orderDate` has low cardinality per day, creating hot partitions.
- `/status` has very few distinct values (e.g., "pending", "shipped", "delivered"), leading to massive hot partitions.

</details>

---

## Question 4: Request Units

A developer performs a point read of a 1 KB item using the Cosmos DB .NET SDK. The account is configured with Session consistency. Approximately how many Request Units (RUs) does this operation consume?

A. 0.5 RU
B. 1 RU
C. 2 RUs
D. 5 RUs

<details>
<summary>Answer</summary>

**B. 1 RU**

A point read (ReadItemAsync with both id and partition key) of a 1 KB item costs approximately **1 RU** with Session, Consistent Prefix, or Eventual consistency. Strong and Bounded Staleness consistency levels would double the read cost to 2 RUs.

</details>

---

## Question 5: Change Feed

You need to implement a solution that processes changes in a Cosmos DB container and updates a materialized view in a separate container. The solution must automatically scale across multiple instances and track processing progress. Which approach should you use?

A. Change feed pull model with FeedIterator
B. Change feed processor with a lease container
C. Azure Cosmos DB triggers (post-trigger)
D. Polling the container with a timer-based query

<details>
<summary>Answer</summary>

**B. Change feed processor with a lease container**

The Change Feed Processor (push model) is the recommended approach for this scenario. It:
- Automatically distributes work across multiple instances using the lease container
- Tracks processing progress via checkpoints in the lease container
- Automatically scales as instances are added or removed

The pull model (A) requires manual checkpoint management. Post-triggers (C) only fire on operations within the same container and must be explicitly requested. Polling (D) is inefficient and doesn't provide ordering guarantees.

</details>

---

## Question 6: SDK Point Read vs Query

A developer is retrieving a single item from Cosmos DB by its id. They are using the following code:

```csharp
var query = new QueryDefinition("SELECT * FROM c WHERE c.id = @id")
    .WithParameter("@id", "item-001");
var iterator = container.GetItemQueryIterator<Product>(query);
```

How should you improve this code for better performance?

A. Add an ORDER BY clause to the query
B. Use `container.ReadItemAsync<Product>("item-001", new PartitionKey("partitionValue"))`
C. Enable cross-partition queries
D. Increase the `MaxItemCount` in query options

<details>
<summary>Answer</summary>

**B. Use `container.ReadItemAsync<Product>("item-001", new PartitionKey("partitionValue"))`**

When you know both the item id and partition key, a **point read** (`ReadItemAsync`) is the most efficient operation. It costs only 1 RU for a 1 KB item, while a query (even one that returns a single item) costs approximately 3+ RUs and has higher latency. Point reads go directly to the specific partition and replica, bypassing the query engine.

</details>

---

## Question 7: Stored Procedures

You need to implement a server-side transaction in Cosmos DB that updates multiple items atomically. The items have different partition key values. What should you do?

A. Write a stored procedure that updates all items in a single call
B. Write a stored procedure per partition key and call each one separately
C. Use a pre-trigger to update all items
D. Use the transactional batch operation in the SDK

<details>
<summary>Answer</summary>

**B. Write a stored procedure per partition key and call each one separately**

Stored procedures in Cosmos DB execute within the scope of a **single logical partition**. They cannot span multiple partition keys. If you need to update items across different partition keys, you must either:
- Call separate stored procedures for each partition key
- Handle the cross-partition logic in your application code

Option D (transactional batch) also only works within a single partition key. Triggers also execute within a single partition and cannot span partition keys.

Note: True cross-partition transactions are not supported in Cosmos DB. You would need to implement a saga pattern or compensating transactions at the application level.

</details>

---

## Question 8: Indexing Policy

You have a Cosmos DB container where most operations are point reads (by id and partition key). Write operations are very frequent. You want to minimize the RU cost of writes. What indexing policy change should you consider?

A. Change indexing mode to "lazy"
B. Set indexing mode to "none"
C. Exclude all paths and include only the paths you query
D. Add composite indexes on all properties

<details>
<summary>Answer</summary>

**C. Exclude all paths and include only the paths you query**

If most operations are point reads (which do not use indexes), you can exclude unnecessary paths from indexing to reduce the RU cost of writes. Each indexed property adds to the write cost. By excluding paths not used in queries, you save RUs on every write operation.

- Option A (lazy mode) is deprecated.
- Option B (none) would completely disable indexing, which prevents all queries except point reads. This could work if you truly only do point reads, but option C is more flexible.
- Option D (composite indexes) adds more indexing overhead, increasing write costs.

</details>

---

## Question 9: Throughput Models

You are building a proof-of-concept application that will run in a single Azure region with sporadic, unpredictable traffic. The application will only be used during business hours and may go hours without any requests. Which throughput model is most cost-effective?

A. Provisioned throughput at 400 RU/s
B. Autoscale throughput with a maximum of 4,000 RU/s
C. Serverless
D. Provisioned throughput at 10,000 RU/s

<details>
<summary>Answer</summary>

**C. Serverless**

Serverless is ideal for development, testing, and proof-of-concept scenarios with sporadic, unpredictable workloads. You only pay for the RUs consumed by actual operations, with no minimum charge during idle periods. It supports a single region, which matches the requirement.

- Provisioned throughput (A, D) charges per hour regardless of usage, wasting money during idle periods.
- Autoscale (B) still has a minimum of 10% of the max (400 RU/s) and charges for the highest scaled throughput per hour.

</details>

---

## Question 10: Change Feed Ordering

A developer asks about the ordering guarantees of the Azure Cosmos DB change feed. Which statement is correct?

A. Changes are ordered globally across all partitions
B. Changes are ordered within each logical partition key
C. Changes are ordered by timestamp across all partitions
D. There is no ordering guarantee in the change feed

<details>
<summary>Answer</summary>

**B. Changes are ordered within each logical partition key**

The Cosmos DB change feed guarantees order of changes **within a logical partition key**. Items with the same partition key appear in the change feed in the order they were modified. However, there is **no guaranteed order across different partition keys**. Each partition's changes are processed independently.

</details>

---

## Question 11: Conflict Resolution

You are configuring a Cosmos DB account with multi-region writes. You need conflicts to be resolved automatically using the document's timestamp. Which conflict resolution policy should you use?

A. Custom conflict resolution with a stored procedure
B. Last Writer Wins (LWW) with the default `_ts` path
C. Last Writer Wins (LWW) with a custom numeric property
D. Manual resolution using the conflicts feed

<details>
<summary>Answer</summary>

**B. Last Writer Wins (LWW) with the default `_ts` path**

Last Writer Wins (LWW) is the default conflict resolution policy. By default, it uses the `_ts` (timestamp) system property. The write with the most recent timestamp wins. This provides automatic, timestamp-based conflict resolution without any custom code.

Option C would be used if you wanted to resolve conflicts based on a custom business property (e.g., priority). Option A and D require custom implementation.

</details>

---

## Question 12: TTL Configuration

You set `DefaultTimeToLive` to 60 on a Cosmos DB container. One of the items in the container has its `ttl` property set to -1. What happens to this item?

A. The item expires after 60 seconds
B. The item never expires
C. The item is deleted immediately
D. An error is thrown because of the conflicting TTL values

<details>
<summary>Answer</summary>

**B. The item never expires**

When an item's `ttl` property is set to `-1`, it overrides the container's `DefaultTimeToLive` and the item **never expires**. The TTL hierarchy is:

1. Container `DefaultTimeToLive` sets the default for all items
2. Individual item `ttl` overrides the container default
3. A value of `-1` at the item level means "never expire"

Other items in the container without a `ttl` property will expire after 60 seconds (the container default).

</details>

---

## Question 13: CosmosClient Best Practices

Which of the following is a best practice when using the CosmosClient in a .NET application?

A. Create a new CosmosClient instance for each database operation
B. Use a single CosmosClient instance per application lifetime (singleton)
C. Create one CosmosClient per database in the account
D. Create one CosmosClient per container in the account

<details>
<summary>Answer</summary>

**B. Use a single CosmosClient instance per application lifetime (singleton)**

The CosmosClient should be used as a **singleton** throughout the application lifetime. It manages connection pooling, caching, and request routing internally. Creating multiple instances wastes resources and can lead to connection exhaustion and poor performance.

The CosmosClient should be disposed when the application shuts down (e.g., in the application's shutdown/dispose lifecycle).

</details>

---

## Question 14: Transactional Batch

You need to create two items and delete one item in a Cosmos DB container as an atomic operation. The items to create have partition key "electronics" and the item to delete has partition key "clothing". Can you use a transactional batch for this?

A. Yes, transactional batch supports cross-partition operations
B. No, transactional batch requires all operations to target the same partition key
C. Yes, but you need to enable multi-region writes first
D. No, transactional batch only supports read operations

<details>
<summary>Answer</summary>

**B. No, transactional batch requires all operations to target the same partition key**

A transactional batch in Cosmos DB requires **all operations in the batch to target the same logical partition key**. Since the items have different partition keys ("electronics" and "clothing"), you cannot use a single transactional batch. You would need to use separate operations and implement application-level transaction semantics (such as the saga pattern).

</details>

---

## Question 15: Consistency and RU Cost

Your Cosmos DB account is configured with Strong consistency. A developer changes the consistency level to Eventual for a specific read request using `ItemRequestOptions`. What happens to the RU cost of that read compared to a Strong consistency read?

A. The RU cost stays the same
B. The RU cost doubles
C. The RU cost is halved (reduced by 50%)
D. The request fails because you cannot change consistency per request

<details>
<summary>Answer</summary>

**C. The RU cost is halved (reduced by 50%)**

Strong and Bounded Staleness consistency levels cost **2x RUs** for reads because the read must be confirmed against multiple replicas. Session, Consistent Prefix, and Eventual consistency cost **1x RUs** for reads. By relaxing from Strong to Eventual on a per-request basis, the read cost is reduced from 2 RUs to 1 RU (for a 1 KB item), effectively halving the cost.

You **can** relax (weaken) the consistency level per request, but you cannot strengthen it beyond the account-level setting. Since the account is set to Strong, you can relax to any weaker level (Bounded Staleness, Session, Consistent Prefix, or Eventual) on a per-request basis.

</details>
