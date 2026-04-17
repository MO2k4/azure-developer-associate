# Cosmos DB for NoSQL with AI Focus --- Study Notes

## 1. Cosmos DB Fundamentals for AI Workloads

### Resource Hierarchy

```
Azure Cosmos DB Account
  |
  +-- Database
  |     |
  |     +-- Container (with vector indexing policy)
  |     |     |
  |     |     +-- Items (documents with embedding vectors)
  |     |
  |     +-- Container (lease container for change feed)
  |
  +-- Database
```

### Account
- Top-level resource, unit of global distribution
- DNS name: `myaccount.documents.azure.com`
- Maximum 50 accounts per subscription (can be increased)

### Database
- Namespace for containers
- Throughput can be provisioned at database level (shared) or container level (dedicated)
- For AI workloads, dedicated throughput on vector-search containers is typical to avoid RU contention

### Container
- Unit of scalability for throughput and storage
- Horizontally partitioned and replicated across regions
- **Vector indexing policy** is configured at the container level
- Items are automatically grouped into logical partitions by partition key
- Maximum logical partition size: **20 GB**
- Maximum throughput per physical partition: **10,000 RU/s**

### Items
- JSON documents, automatically indexed by default
- Maximum item size: **2 MB** (including embedding vectors and metadata)
- For AI workloads, items typically contain: document text, metadata, and an embedding vector (array of floats)

---

## 2. Consistency Levels

Cosmos DB offers five consistency levels from strongest to weakest. AI workloads have specific trade-offs for each.

### 1. Strong
- **Guarantees**: Linearizability --- reads always return the most recent committed write
- **RU cost**: 2x for reads
- **AI use case**: Rarely needed. Use when an AI agent must read its own writes immediately across regions (financial AI assistants)
- **Limitation**: Not available with multi-region writes

### 2. Bounded Staleness
- **Guarantees**: Reads lag behind writes by at most K versions or T time interval
- **Defaults**: K=100,000 versions or T=5 minutes
- **RU cost**: 2x for reads
- **AI use case**: Multi-region RAG where slightly stale embeddings are acceptable but ordering matters

### 3. Session (DEFAULT)
- **Guarantees**: Within a single client session --- read your own writes, monotonic reads
- **RU cost**: 1x for reads
- **AI use case**: Best for most AI applications. A user chat session reads its own conversation history and vector search results consistently. Other users may see slightly older data.
- **Why default**: Best balance for AI workloads where each user interacts within their own session

### 4. Consistent Prefix
- **Guarantees**: Reads never see out-of-order writes
- **RU cost**: 1x for reads
- **AI use case**: Event-sourced AI pipelines where order of embedding updates matters but some lag is fine

### 5. Eventual
- **Guarantees**: No ordering guarantee; replicas eventually converge
- **RU cost**: 1x (lowest)
- **AI use case**: Analytics workloads reading aggregated embedding data, non-critical recommendation caches

### Key Exam Points
- **Default is Session** --- best for most AI chat and RAG scenarios
- Consistency can be **relaxed per request** but never strengthened beyond account-level
- Strong and Bounded Staleness cost **2x RUs** for reads
- Strong consistency is **not available** with multi-region writes

---

## 3. Partition Keys for AI Workloads

### Choosing a Partition Key

A good partition key for AI workloads should:
1. **Have high cardinality** --- many distinct values to distribute embeddings evenly
2. **Align with query patterns** --- vector searches within a single partition are more efficient
3. **Distribute storage evenly** --- no single partition should dominate (e.g., one tenant storing all documents)
4. **Support the access pattern** --- point reads by document ID + partition key for retrieval after vector search

### AI-Specific Partition Key Patterns

| Scenario | Good Key | Bad Key | Reason |
|----------|----------|---------|--------|
| Multi-tenant RAG | `/tenantId` | `/category` | Tenant isolation, even distribution |
| AI agent memory | `/sessionId` or `/userId` | `/timestamp` | Session-scoped retrieval |
| Document embeddings | `/documentType` or `/collectionId` | `/id` | Groups related embeddings for filtered vector search |
| Product recommendations | `/categoryId` | `/brand` | Category-scoped similarity search |

### Hierarchical Partition Keys
Cosmos DB supports up to 3 levels for more granular distribution:
```
/tenantId / /documentType / /chunkId
```

This is useful for multi-tenant RAG where you want to scope vector searches to a tenant and document type.

### Cross-Partition Queries
- Vector searches that span multiple partitions are **cross-partition queries** (fan-out)
- These cost more RUs and have higher latency
- Design partition keys so that most vector searches target a single partition

---

## 4. Vector Search in Cosmos DB

### Overview
Cosmos DB for NoSQL supports native vector search, enabling similarity-based retrieval of items containing embedding vectors. This is the foundation for RAG (Retrieval-Augmented Generation) patterns.

### Embedding Storage Pattern
Store embeddings alongside document data in the same item:

```json
{
  "id": "doc-chunk-001",
  "tenantId": "tenant-A",
  "text": "Azure Functions supports multiple trigger types including HTTP, timer, and queue triggers.",
  "source": "az-functions-notes.md",
  "chunkIndex": 3,
  "embedding": [0.0123, -0.0456, 0.0789, ...],
  "metadata": {
    "createdAt": "2026-01-15T10:00:00Z",
    "tokenCount": 42
  }
}
```

**Key design decisions:**
- Store embeddings as an array of floats (`float32` or `float16` for reduced storage)
- Keep chunk text alongside the vector for retrieval without a second lookup
- Include metadata for filtering (source, date, tenant)

### Vector Indexing Policies

Configure vector indexing in the container's indexing policy:

```json
{
  "indexingMode": "consistent",
  "automatic": true,
  "includedPaths": [{ "path": "/*" }],
  "excludedPaths": [{ "path": "/embedding/*" }],
  "vectorIndexes": [
    {
      "path": "/embedding",
      "type": "diskANN"
    }
  ]
}
```

**Important:** Exclude the embedding path from the regular index (`excludedPaths`) to avoid indexing the vector as a regular property, which wastes RUs on writes.

### Container Vector Policy

Define the vector embedding properties on the container:

```json
{
  "vectorEmbeddings": [
    {
      "path": "/embedding",
      "dataType": "float32",
      "dimensions": 1536,
      "distanceFunction": "cosine"
    }
  ]
}
```

**Parameters:**
- `path`: The JSON path to the embedding property
- `dataType`: `float32`, `float16`, `int8`, or `uint8`
- `dimensions`: Number of dimensions (must match your embedding model, e.g., 1536 for text-embedding-ada-002, 3072 for text-embedding-3-large)
- `distanceFunction`: `cosine`, `euclidean`, or `dotproduct`

### Vector Index Types

| Index Type | Best For | Accuracy | Latency | Memory | Max Dimensions |
|-----------|---------|----------|---------|--------|---------------|
| **flat** | Small datasets (< 5,000 items per partition) | Exact (100%) | Higher | Low | No limit |
| **quantizedFlat** | Medium datasets where memory matters | High (~95%) | Medium | Lower (compressed) | No limit |
| **diskANN** | Large datasets (production RAG) | High (~95-98%) | Lowest | Optimized (disk-based) | No limit |

**Exam tip:** DiskANN is the recommended index type for production RAG workloads. Flat is for small datasets or when exact results are required. QuantizedFlat compresses vectors to reduce memory but is largely superseded by DiskANN for production use.

### DiskANN Integration
- DiskANN (Disk-based Approximate Nearest Neighbor) is Microsoft Research's vector indexing algorithm
- Stores the index on SSD/disk rather than entirely in memory
- Scales to billions of vectors while maintaining low latency
- Best choice for production AI applications with large embedding collections
- Automatically managed by Cosmos DB --- no tuning required

### Vector Search Queries

Use the `VectorDistance` function in SQL queries:

```sql
SELECT TOP 10 c.id, c.text, c.source,
  VectorDistance(c.embedding, @queryVector) AS score
FROM c
WHERE c.tenantId = @tenantId
ORDER BY VectorDistance(c.embedding, @queryVector)
```

**Key points:**
- `VectorDistance` computes the distance between two vectors using the configured distance function
- Lower distance = more similar (for cosine and euclidean)
- Use `TOP N` to limit results (typical: 3-10 for RAG)
- Combine with `WHERE` filters to scope the search (e.g., by tenant, document type)
- Filter predicates are applied **before** the vector search when the filter is on the partition key

### RU Cost for Vector Search
- Vector search operations cost more RUs than point reads
- Cost depends on: index type, number of dimensions, number of results, dataset size
- Approximate range: **5-50 RUs** for a typical vector search returning 10 results
- Point read of a 1 KB item: **1 RU** (use point reads to fetch full documents after vector search returns IDs)
- Monitor costs via the `x-ms-request-charge` response header

---

## 5. SDK Operations (.NET v3)

### Key Classes

| Class | Purpose |
|-------|---------|
| `CosmosClient` | Entry point; singleton per application lifetime |
| `Database` | Represents a database; create/delete containers |
| `Container` | CRUD operations, vector search queries |
| `ItemResponse<T>` | Response with item, status code, RU charge |
| `FeedIterator<T>` | Iterator for query results (including vector search) |
| `QueryDefinition` | Parameterized query builder |

### CosmosClient Best Practices
- Use a **singleton** instance per application lifetime
- Configure `CosmosClientOptions` for serialization, connection mode, consistency
- Use **Direct** connection mode (default, recommended) for lowest latency
- Use **Gateway** mode only when firewalls block direct TCP connections

### Point Read vs Query
- **Point read**: `container.ReadItemAsync<T>(id, partitionKey)` --- 1 RU for 1 KB, most efficient
- **Query**: SQL-like syntax via `container.GetItemQueryIterator<T>()` --- costs more RUs
- **Vector search**: Uses query with `VectorDistance` --- costs more than regular queries

### Creating a Container with Vector Policy

```csharp
ContainerProperties properties = new("embeddings", "/tenantId")
{
    VectorEmbeddingPolicy = new VectorEmbeddingPolicy(new[]
    {
        new Embedding
        {
            Path = "/embedding",
            DataType = VectorDataType.Float32,
            Dimensions = 1536,
            DistanceFunction = DistanceFunction.Cosine
        }
    }),
    IndexingPolicy = new IndexingPolicy
    {
        VectorIndexes = new[]
        {
            new VectorIndexPath
            {
                Path = "/embedding",
                Type = VectorIndexType.DiskANN
            }
        }
    }
};

Container container = await database.CreateContainerIfNotExistsAsync(properties, throughput: 1000);
```

### Performing a Vector Search

```csharp
float[] queryEmbedding = await GetEmbeddingAsync("What are Azure Functions triggers?");

var query = new QueryDefinition(
    "SELECT TOP @topN c.id, c.text, c.source, VectorDistance(c.embedding, @embedding) AS score " +
    "FROM c WHERE c.tenantId = @tenantId ORDER BY VectorDistance(c.embedding, @embedding)")
    .WithParameter("@topN", 10)
    .WithParameter("@embedding", queryEmbedding)
    .WithParameter("@tenantId", "tenant-A");

var results = new List<SearchResult>();
using var iterator = container.GetItemQueryIterator<SearchResult>(query);
while (iterator.HasMoreResults)
{
    var response = await iterator.ReadNextAsync();
    results.AddRange(response);
    Console.WriteLine($"Request charge: {response.RequestCharge} RUs");
}
```

---

## 6. Request Units (RUs)

### What is a Request Unit?
A normalized measure of database operation cost. Abstracts CPU, IOPS, and memory.

**Baseline**: Point read of a 1 KB item by ID + partition key = **1 RU**

### Throughput Models

| Model | Description | Best For |
|-------|-------------|----------|
| **Provisioned (Manual)** | Fixed RU/s (min 400) | Predictable AI workloads |
| **Autoscale** | Scales between 10%-100% of max RU/s | Variable RAG query patterns |
| **Serverless** | Pay per RU consumed, max 5,000 RU/s burst | Dev/test, light AI prototypes |

### RU Cost Estimates for AI Operations

| Operation | Approximate RU Cost |
|-----------|-------------------|
| Point read (1 KB item) | 1 RU |
| Write (1 KB item without embedding) | ~5-6 RUs |
| Write (item with 1536-dim embedding) | ~10-20 RUs |
| Single-partition query (no vector) | ~3 RUs |
| Vector search (10 results, diskANN) | ~10-50 RUs |
| Cross-partition vector search | Higher (varies) |

**Exam tip:** Writing items with embeddings costs more RUs than writing items without embeddings because the vector index must be updated. Use the `x-ms-request-charge` header to measure actual costs.

---

## 7. Change Feed for AI Pipelines

The change feed captures inserts and updates to items in a container. It is the backbone for keeping vector indexes synchronized with source data.

### AI-Specific Change Feed Patterns

1. **Embedding generation pipeline**: Source documents are written to Cosmos DB. Change feed triggers an Azure Function that generates embeddings (via Azure OpenAI) and writes the enriched item back.
2. **Index synchronization**: When source data changes, change feed propagates updates to a separate vector search container or Azure AI Search index.
3. **AI agent memory updates**: Change feed detects new conversation turns and triggers summarization or memory consolidation.

### Push Model (Recommended)

#### Azure Functions Trigger
- Simplest consumption model
- Uses a **lease container** to track progress (partition key must be `/id`)
- Handles scaling and checkpointing automatically
- Processes changes in order **within a logical partition**

#### Change Feed Processor (CFP)
- Part of the .NET SDK for more control
- Components: monitored container, lease container, host instance, delegate handler
- Automatically distributes work across multiple instances

### Key Exam Points
- Change feed captures **inserts and updates** (not deletes by default)
- Order is guaranteed **within a logical partition key**
- Items appear exactly once in the change feed
- Lease container must have partition key `/id`
- Change feed reads consume RUs

---

## 8. AI Agent Memory Patterns

### Conversation History Storage
Store each conversation turn as a separate item:

```json
{
  "id": "turn-005",
  "sessionId": "session-abc123",
  "userId": "user-42",
  "role": "user",
  "content": "How do I configure auto-scaling for Azure Functions?",
  "timestamp": "2026-01-15T10:05:00Z",
  "embedding": [0.012, -0.045, ...]
}
```

Partition by `/sessionId` for efficient retrieval of conversation context.

### Memory Consolidation Pattern
1. Store raw conversation turns with embeddings
2. Periodically (via change feed or timer) summarize old turns into a "memory summary" item
3. Use vector search to retrieve relevant past context for the current query
4. Combine retrieved context with the current turn before sending to the LLM

### Session State with TTL
Use Cosmos DB TTL to automatically expire old sessions:
- Set container `DefaultTimeToLive` to expire sessions after 24 hours
- Override per item: set `ttl: -1` on bookmarked or important conversations

---

## 9. Indexing Policies for AI Workloads

### Recommended Indexing Strategy

```json
{
  "indexingMode": "consistent",
  "automatic": true,
  "includedPaths": [
    { "path": "/tenantId/?" },
    { "path": "/documentType/?" },
    { "path": "/source/?" },
    { "path": "/metadata/createdAt/?" }
  ],
  "excludedPaths": [
    { "path": "/*" }
  ],
  "vectorIndexes": [
    {
      "path": "/embedding",
      "type": "diskANN"
    }
  ]
}
```

**Rationale:**
- Exclude `/*` by default to minimize write RU cost
- Include only the paths used in `WHERE` filters (tenant, type, source, date)
- Vector indexes are defined separately and are not affected by includedPaths/excludedPaths
- Exclude the embedding array from the regular index to avoid wasted RUs

### Composite Indexes
Add composite indexes for queries that ORDER BY multiple properties:

```json
{
  "compositeIndexes": [
    [
      { "path": "/tenantId", "order": "ascending" },
      { "path": "/metadata/createdAt", "order": "descending" }
    ]
  ]
}
```

---

## 10. Global Distribution for AI Applications

### Multi-Region Reads for RAG
- Replicate embedding data to regions close to users for low-latency vector search
- Use Session consistency (default) for read-your-own-writes within a user session
- Configure preferred regions in the SDK to route reads to the nearest replica

### Multi-Region Writes
- Strong consistency is **not available** with multi-region writes
- Use Bounded Staleness or Session for multi-region write scenarios
- Conflict resolution: Last Writer Wins (default, uses `_ts` timestamp) or custom merge stored procedure

### SLAs
- **99.999% availability** for multi-region accounts (read and write)
- **99.99% availability** for single-region accounts
- < 10ms latency for reads and writes at the 99th percentile
