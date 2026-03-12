# Azure Cosmos DB -- Comprehensive Study Notes

## 1. Cosmos DB Fundamentals

### What is Azure Cosmos DB?
Azure Cosmos DB is a fully managed, globally distributed, multi-model NoSQL database service. It is designed for modern app development with guaranteed low latency, high availability, and elastic scalability.

### Key Benefits
- **Global distribution**: Transparently replicate data to any number of Azure regions with multi-region reads and writes
- **Turnkey replication**: Add or remove regions at any time without downtime
- **Multi-model support**: Supports multiple data models and APIs from a single backend
- **Elastic scalability**: Throughput and storage scale independently and elastically
- **Guaranteed SLAs**: Industry-leading comprehensive SLAs
  - **99.999% availability** for multi-region accounts (both read and write)
  - **99.99% availability** for single-region accounts
  - < 10ms latency for reads and writes at the 99th percentile
  - Guaranteed throughput and consistency

### Use Cases
- IoT and telematics (high-volume ingestion, low-latency reads)
- Retail and marketing (catalog data, event sourcing with change feed)
- Gaming (low-latency reads/writes for player data)
- Web and mobile applications (globally distributed user data)

---

## 2. Resource Hierarchy

Cosmos DB organizes resources in a clear hierarchy:

```
Azure Cosmos DB Account
  |
  +-- Database
  |     |
  |     +-- Container
  |     |     |
  |     |     +-- Items (documents, rows, nodes, edges)
  |     |     +-- Stored Procedures
  |     |     +-- Triggers
  |     |     +-- User-Defined Functions (UDFs)
  |     |
  |     +-- Container
  |
  +-- Database
```

### Account
- Top-level resource, unit of global distribution
- Associate with a DNS name (e.g., `myaccount.documents.azure.com`)
- Maximum of 50 Azure Cosmos DB accounts per subscription (can be increased via support request)

### Database
- Analogous to a namespace
- Unit of management for a set of containers
- Throughput can be provisioned at the database level (shared throughput) or container level (dedicated throughput)

### Container
- Unit of scalability for both throughput and storage
- Horizontally partitioned and replicated across regions
- Maps to API-specific concepts:
  - **NoSQL API**: Container
  - **MongoDB API**: Collection
  - **Cassandra API**: Table
  - **Gremlin API**: Graph
  - **Table API**: Table
- Items added to a container are automatically grouped into logical partitions based on the partition key
- Throughput can be **dedicated** (reserved for this container) or **shared** (from the database pool)

### Items
- Depending on the API: documents (NoSQL), rows (Cassandra), nodes/edges (Gremlin), items (Table)
- Automatically indexed by default
- Maximum item size: **2 MB** (including metadata and all properties)

---

## 3. APIs

Azure Cosmos DB supports multiple APIs. You choose the API when creating the account -- it cannot be changed later.

### NoSQL API (Core/SQL)
- **Native Cosmos DB API** -- first-class support, always gets new features first
- Uses JSON documents and SQL-like query language
- Best for: New projects with no existing database, applications needing flexible schema
- SDK support in .NET, Java, Python, Node.js
- **This is the API most heavily tested on AZ-204**

### MongoDB API
- Wire protocol compatible with MongoDB
- Use existing MongoDB drivers, tools, and expertise
- Best for: Migrating existing MongoDB workloads to Cosmos DB
- Does not support all MongoDB features (check compatibility)

### Cassandra API
- Wire protocol compatible with Apache Cassandra
- Uses CQL (Cassandra Query Language)
- Best for: Migrating existing Cassandra workloads

### Gremlin API (Graph)
- Supports Apache TinkerPop graph traversal language
- Best for: Applications with complex relationships (social networks, recommendation engines, knowledge graphs)

### Table API
- Compatible with Azure Table Storage but with additional capabilities (global distribution, guaranteed latency)
- Best for: Migrating from Azure Table Storage for premium features
- Key-value pair model

### Choosing an API (Exam Tip)
- Default choice for new applications: **NoSQL API**
- Existing MongoDB/Cassandra apps: Use the corresponding API for migration
- Graph relationships: **Gremlin**
- Simple key-value, migrating from Table Storage: **Table API**

---

## 4. Consistency Levels

Cosmos DB offers five well-defined consistency levels, listed from strongest to weakest:

### 1. Strong
- **Guarantees**: Linearizability. Reads always return the most recent committed write.
- **Trade-off**: Highest latency, lowest throughput, higher RU cost (2x read cost)
- **Use case**: Financial transactions, inventory management where accuracy is critical
- **Limitation**: Not available for multi-region write accounts. Only available in single-write-region configurations.
- **RU cost**: 2x for reads

### 2. Bounded Staleness
- **Guarantees**: Reads lag behind writes by at most K versions (updates) or T time interval, whichever is reached first
- **Defaults**: K=100,000 versions or T=5 minutes (configurable)
- **For single region**: Same as Strong consistency
- **Trade-off**: Predictable staleness window
- **Use case**: Applications that need strong consistency but across multiple regions
- **RU cost**: 2x for reads

### 3. Session (DEFAULT)
- **Guarantees**: Within a single client session -- read your own writes, monotonic reads, monotonic writes, consistent prefix
- **Trade-off**: Consistency is scoped to the session; other sessions may see older data
- **Use case**: Most web/mobile applications (user reads their own updates)
- **Why default**: Best balance of consistency and performance for most applications
- **RU cost**: 1x for reads

### 4. Consistent Prefix
- **Guarantees**: Reads never see out-of-order writes. If writes are A, B, C, a reader sees A, AB, or ABC -- never A, C or B, A
- **Trade-off**: No guarantee on how stale the data is
- **Use case**: Applications where order matters but some lag is acceptable (social media feeds)
- **RU cost**: 1x for reads

### 5. Eventual
- **Guarantees**: No ordering guarantee. Replicas eventually converge.
- **Trade-off**: Weakest consistency, but highest availability and lowest latency
- **Use case**: Non-critical data like "likes" counts, page view counters
- **RU cost**: 1x for reads (lowest)

### Key Exam Points
- **Default consistency level is Session**
- Consistency can be **relaxed** (weakened) per request but never strengthened beyond the account-level setting
- Strong and Bounded Staleness cost **2x RUs** for reads
- Strong consistency is **not available** with multi-region writes
- All five levels provide the same write latency -- consistency only affects reads

---

## 5. Partition Keys

### Concepts

**Logical Partition**: A set of items that share the same partition key value. All items with the same partition key belong to the same logical partition.

**Physical Partition**: Cosmos DB internally manages physical partitions. One or more logical partitions map to a single physical partition. Physical partitions are transparent to the application.

**Partition Key**: A property in each item that Cosmos DB uses to distribute data. Defined at container creation and cannot be changed (without creating a new container).

### Choosing a Good Partition Key
A good partition key should:
1. **Have high cardinality** -- many distinct values to distribute data evenly
2. **Distribute requests evenly** -- avoid hot partitions where one partition gets disproportionate traffic
3. **Distribute storage evenly** -- no single logical partition should dominate storage
4. **Be used in most queries** -- to avoid expensive cross-partition queries

### Logical Partition Limits
- Maximum size of a logical partition: **20 GB**
- Maximum throughput per physical partition: **10,000 RU/s**

### Examples of Good vs Bad Partition Keys

| Scenario | Good Key | Bad Key |
|----------|----------|---------|
| E-commerce orders | `/customerId` | `/orderDate` (low cardinality per day) |
| IoT telemetry | `/deviceId` | `/region` (too few values) |
| Multi-tenant SaaS | `/tenantId` | `/status` (only a few values) |

### Cross-Partition Queries
- Queries that do not include the partition key in the WHERE clause become **cross-partition queries** (fan-out queries)
- These are more expensive in RUs and have higher latency
- Point reads (by id + partition key) are the most efficient operation: **1 RU for a 1 KB item**

### Synthetic Partition Keys
When no single property is a good partition key, create a synthetic key by combining properties:
```json
{
  "id": "123",
  "tenantId": "A",
  "category": "electronics",
  "partitionKey": "A-electronics"
}
```

### Hierarchical Partition Keys (Preview/GA)
Cosmos DB supports up to 3 levels of partition keys for more granular data distribution:
```
/tenantId / /userId / /sessionId
```

---

## 6. Request Units (RUs)

### What is a Request Unit?
A Request Unit (RU) is a normalized measure of the cost of database operations. It abstracts CPU, IOPS, and memory into a single unit.

**Baseline**: A point read (by id and partition key) of a 1 KB item = **1 RU**

### Factors That Affect RU Cost
- **Item size**: Larger items cost more RUs
- **Indexing**: More indexed properties = more RUs for writes
- **Consistency level**: Strong and Bounded Staleness = 2x read RU cost
- **Query complexity**: Queries with more filters, joins, ORDER BY, aggregations cost more
- **Cross-partition queries**: Fan-out queries cost more than single-partition queries

### Throughput Provisioning Models

#### 1. Provisioned Throughput (Manual)
- Set a specific number of RU/s (minimum 400 RU/s per container, 400 RU/s per database)
- Billed per hour for the provisioned amount regardless of usage
- Best for: Predictable, steady workloads

#### 2. Autoscale Throughput
- Set a maximum RU/s; Cosmos DB scales between 10% of max and max
- Example: Set max 10,000 RU/s, scales between 1,000 and 10,000
- Billed for the highest RU/s scaled to in each hour
- Best for: Variable or unpredictable workloads

#### 3. Serverless
- No provisioned throughput; pay per RU consumed
- Maximum 5,000 RU/s burst
- Single region only
- Best for: Development, testing, light and sporadic workloads
- **Not suitable for production workloads requiring global distribution**

### RU Estimation Guidelines
| Operation | Approximate RU Cost |
|-----------|-------------------|
| Point read (1 KB item) | 1 RU |
| Write (1 KB item) | ~5-6 RUs |
| Query (single partition, returns 1 item) | ~3 RUs |
| Cross-partition query | Higher (varies) |
| Stored procedure execution | Varies by complexity |

Use the response headers (`x-ms-request-charge`) to see exact RU cost of any operation.

---

## 7. SDK Operations (.NET v3)

### Key Classes

| Class | Purpose |
|-------|---------|
| `CosmosClient` | Entry point; manages connection to Cosmos DB account |
| `Database` | Represents a database; create/delete containers |
| `Container` | Represents a container; CRUD operations on items |
| `ItemResponse<T>` | Response from item operations; contains the item, status code, RU charge |
| `FeedIterator<T>` | Iterator for query results |
| `QueryDefinition` | Parameterized query builder |

### CosmosClient Best Practices
- Use a **singleton** CosmosClient instance per application lifetime
- Dispose when the application shuts down
- Use `CosmosClientOptions` to configure serialization, consistency, connection mode, etc.

### Point Read vs Query
- **Point read**: `container.ReadItemAsync<T>(id, partitionKey)` -- most efficient, 1 RU for 1 KB
- **Query**: Uses SQL-like syntax, can return multiple items, costs more RUs

### Connection Modes
- **Direct** (default, recommended): Connects directly to backend replicas via TCP
- **Gateway**: Routes through the Cosmos DB gateway via HTTPS; use when direct connectivity is restricted by firewalls

---

## 8. Change Feed

The change feed is a persistent, ordered log of changes (inserts and updates) to items in a container. Deletes are not captured by default (use soft-delete pattern or TTL).

### Push Model (Recommended)

#### Azure Functions Trigger
- Simplest way to consume the change feed
- Azure Functions automatically polls for changes and invokes your function
- Uses a **lease container** to track progress
- Handles scaling and checkpointing automatically

#### Change Feed Processor (CFP)
- Part of the .NET SDK
- Components:
  1. **Monitored container**: The container being watched
  2. **Lease container**: Stores state/checkpoints (must be in the same account)
  3. **Host**: The compute instance running the processor (identified by instance name)
  4. **Delegate**: Your handler function that processes changes
- Automatically distributes work across multiple instances
- Supports multiple observers for a single container

### Pull Model
- Client explicitly requests changes from the change feed
- More control over processing pace
- Uses `FeedIterator` to pull changes for specific partition key ranges
- Useful for one-time migration or specific partition processing

### Change Feed Estimator
- Monitors the lag between the change feed processor and the actual changes
- Useful for autoscaling the number of processor instances

### Key Points for the Exam
- Change feed captures **inserts and updates** (not deletes by default)
- Order is guaranteed **within a logical partition key**
- No guaranteed order across partition keys
- Items appear in the change feed **exactly once**
- The lease container must have a partition key of `/id`
- Change feed reads cost RUs

---

## 9. Indexing

### Automatic Indexing
By default, Cosmos DB automatically indexes **all properties** in every item. This enables flexible queries without schema management.

### Indexing Policy
You can customize indexing behavior to optimize RU consumption:

```json
{
  "indexingMode": "consistent",
  "automatic": true,
  "includedPaths": [
    { "path": "/*" }
  ],
  "excludedPaths": [
    { "path": "/largeProperty/*" },
    { "path": "/_etag/?" }
  ]
}
```

### Indexing Modes
- **Consistent** (default): Index is updated synchronously with writes
- **None**: Indexing is disabled on the container; use when container is a pure key-value store (point reads only)

Note: **Lazy** indexing mode has been deprecated.

### Path Syntax
- `/*` -- includes all properties recursively
- `/propertyName/?` -- includes the specific scalar property
- `/propertyName/*` -- includes all paths under the property
- `/_etag/?` -- commonly excluded to save RUs on writes

### Composite Indexes
Required for:
- Queries with ORDER BY on multiple properties
- Queries with filters on multiple properties combined with ORDER BY
- Improve efficiency of queries with multiple equality or range filters

```json
{
  "compositeIndexes": [
    [
      { "path": "/city", "order": "ascending" },
      { "path": "/lastName", "order": "ascending" }
    ]
  ]
}
```

### Spatial Indexes
- Used for geospatial queries (ST_DISTANCE, ST_WITHIN, ST_INTERSECTS)
- Support Point, Polygon, MultiPolygon, LineString geometry types

---

## 10. Server-Side Programming

All server-side programming in Cosmos DB uses **JavaScript** and executes within the scope of a **single logical partition**.

### Stored Procedures
- Written in JavaScript, execute on the server within a single partition
- Run within a **transaction** (ACID) scoped to a single logical partition
- Must specify the partition key value when executing
- Use the `getContext()` object to access request/response and the container
- Have a bounded execution time; use continuation tokens for long-running operations

### Pre-Triggers
- Execute **before** an item operation (create, replace, delete)
- Cannot have input parameters
- Registered per operation and must be specified in the request
- Run in the same transaction as the main operation

### Post-Triggers
- Execute **after** an item operation
- Run in the same transaction -- if the trigger fails, the entire transaction is rolled back
- Not guaranteed to execute (e.g., if the main operation fails)

### User-Defined Functions (UDFs)
- Extend the SQL query language with custom business logic
- Can be used in queries like built-in functions
- Read-only; cannot modify data
- Example: custom formatting, calculations, business rules in queries

### Key Exam Points
- Server-side code runs within **a single partition key** scope
- Stored procedures provide **ACID transactions** scoped to a logical partition
- Triggers must be explicitly specified in the request options -- they do not fire automatically
- All server-side code is JavaScript (even if you use the .NET SDK to invoke them)

---

## 11. Conflict Resolution

When multi-region writes are enabled, conflicts can occur when the same item is updated concurrently in different regions.

### Last Writer Wins (LWW)
- Default conflict resolution policy
- By default, uses the system-generated `_ts` (timestamp) property
- You can specify a custom property for conflict resolution (must be a numeric type)
- The write with the highest conflict resolution path value wins

### Custom Resolution
- Implemented via a stored procedure (merge procedure)
- Called automatically when a conflict is detected
- If no stored procedure is registered, conflicts are written to the conflicts feed for manual resolution

### Conflict Feed
- When using custom resolution without a stored procedure, conflicts are stored in the conflicts feed
- Application can read and resolve conflicts manually
- Conflicts expire after a configurable TTL (default: 24 hours)

---

## 12. Time to Live (TTL)

TTL allows automatic deletion of items after a specified period.

### Configuration Levels

1. **Container level**: Set `DefaultTimeToLive` on the container
   - `-1`: TTL enabled but no default expiration (items live forever unless overridden per item)
   - `null` or not set: TTL disabled
   - Positive integer `n`: Items expire `n` seconds after last modification

2. **Item level**: Set `ttl` property on individual items
   - Overrides the container default
   - `-1`: Item never expires (even if container has a default)
   - Positive integer `n`: Item expires `n` seconds after last modification
   - Only works if container TTL is enabled (not null)

### Key Points
- TTL deletion consumes RUs (leftover RUs not used by user operations)
- Expired items are deleted in the background
- Expired items may still appear in query results until they are physically deleted
- TTL is based on the `_ts` (last modified timestamp) of the item
