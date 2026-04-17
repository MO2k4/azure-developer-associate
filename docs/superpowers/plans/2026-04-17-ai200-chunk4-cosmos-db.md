# AI-200 Migration — Chunk 4: Cosmos DB (reshaped)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

Goal: Rewrite `02-cosmos-db/01-cosmos-nosql-ai/` to reframe Cosmos DB for AI workloads: vector search, embedding storage, DiskANN, partitioning, consistency, SDK patterns, change feed, RU estimation.

Files affected: 02-cosmos-db/01-cosmos-nosql-ai/README.md, notes.md, cheat-sheet.md, practice-questions.md, hands-on-lab.md, code-examples/

---

## Task 1: Cosmos DB for NoSQL with AI Focus --- Full Reshape

### Context
Rewrite `02-cosmos-db/01-cosmos-nosql-ai/` to reframe Cosmos DB through an AI workloads lens. Keep consistency levels, partitioning, SDK basics, and change feed. Add vector search, embedding storage, vector indexing, DiskANN. De-emphasize stored procedures, UDFs, triggers.

### Step 1.1: Write `02-cosmos-db/01-cosmos-nosql-ai/README.md`

- [ ] Write `02-cosmos-db/01-cosmos-nosql-ai/README.md` with the following content:

```markdown
# Cosmos DB for NoSQL with AI Focus

## Overview

Azure Cosmos DB for NoSQL is the backbone data store for AI-powered applications on Azure. This topic covers Cosmos DB fundamentals through the lens of building intelligent applications --- vector search for retrieval-augmented generation (RAG), embedding storage patterns, and AI agent memory, alongside the foundational partitioning, consistency, and SDK knowledge required for the AI-200 exam.

## Learning Objectives

After completing this topic, you will be able to:

- Configure Cosmos DB containers with vector indexing policies for embedding storage
- Choose the correct vector search algorithm (flat, quantizedFlat, diskANN) based on dataset size and latency requirements
- Design partition key strategies for AI workloads (multi-tenant RAG, agent memory)
- Select appropriate consistency levels for AI-assisted read/write patterns
- Use the .NET SDK v3 to perform vector similarity searches and CRUD operations
- Implement change feed patterns to keep vector indexes synchronized
- Estimate RU costs for vector search operations versus point reads

## Exam Relevance (AI-200)

- **High weight** --- Cosmos DB is a primary data store topic across multiple exam objectives
- Expect questions on vector indexing policy configuration, DiskANN vs flat index trade-offs, consistency levels for AI workloads, and partition key design for multi-tenant RAG scenarios
- SDK operations (point reads, queries, vector search) appear in code-based questions

## Prerequisites

- Azure subscription with Cosmos DB for NoSQL provisioned
- .NET 8 SDK installed
- Familiarity with embeddings and vector similarity concepts

## Files in This Topic

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes covering Cosmos DB for AI workloads |
| [cheat-sheet.md](cheat-sheet.md) | CLI commands, configuration defaults, vector indexing quick reference |
| [practice-questions.md](practice-questions.md) | 10 multiple-choice questions with detailed explanations |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step labs for vector search and embedding storage |
| [code-examples/](code-examples/) | C# examples for vector operations and SDK patterns |
```

### Step 1.2: Write `02-cosmos-db/01-cosmos-nosql-ai/notes.md`

- [ ] Write `02-cosmos-db/01-cosmos-nosql-ai/notes.md` with the following content:

```markdown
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
```

### Step 1.3: Write `02-cosmos-db/01-cosmos-nosql-ai/cheat-sheet.md`

- [ ] Write `02-cosmos-db/01-cosmos-nosql-ai/cheat-sheet.md` with the following content:

```markdown
# Cheat Sheet --- Cosmos DB for NoSQL with AI Focus

## Azure CLI --- Cosmos DB Commands

```bash
# Create a Cosmos DB account
az cosmosdb create --name mycosmosai --resource-group myRG \
  --default-consistency-level Session --locations regionName=eastus

# Create a database with autoscale
az cosmosdb sql database create --account-name mycosmosai \
  --resource-group myRG --name EmbeddingsDB \
  --max-throughput 4000

# Create a container with partition key (vector policy requires REST/SDK)
az cosmosdb sql container create --account-name mycosmosai \
  --resource-group myRG --database-name EmbeddingsDB \
  --name Embeddings --partition-key-path "/tenantId" \
  --max-throughput 4000

# List databases
az cosmosdb sql database list --account-name mycosmosai \
  --resource-group myRG --output table

# List containers
az cosmosdb sql container list --account-name mycosmosai \
  --resource-group myRG --database-name EmbeddingsDB --output table

# Show container details (including indexing policy)
az cosmosdb sql container show --account-name mycosmosai \
  --resource-group myRG --database-name EmbeddingsDB \
  --name Embeddings

# Update indexing policy from JSON file
az cosmosdb sql container update --account-name mycosmosai \
  --resource-group myRG --database-name EmbeddingsDB \
  --name Embeddings --idx @indexing-policy.json

# Show account keys
az cosmosdb keys list --name mycosmosai --resource-group myRG

# Show connection strings
az cosmosdb keys list --name mycosmosai --resource-group myRG --type connection-strings

# Add a region
az cosmosdb update --name mycosmosai --resource-group myRG \
  --locations regionName=eastus failoverPriority=0 \
  --locations regionName=westeurope failoverPriority=1

# Change consistency level
az cosmosdb update --name mycosmosai --resource-group myRG \
  --default-consistency-level BoundedStaleness

# Delete account
az cosmosdb delete --name mycosmosai --resource-group myRG --yes
```

## Vector Index Types --- Quick Reference

| Index Type | Dataset Size | Accuracy | Latency | Use Case |
|-----------|-------------|----------|---------|----------|
| `flat` | < 5,000 items/partition | Exact (100%) | Higher | Dev/test, small datasets |
| `quantizedFlat` | Medium | ~95% | Medium | Memory-constrained scenarios |
| `diskANN` | Large (production) | ~95-98% | Lowest | Production RAG, large-scale AI |

## Distance Functions

| Function | Range | Similarity | Use Case |
|----------|-------|-----------|----------|
| `cosine` | 0 to 2 | Lower = more similar | Text embeddings (most common) |
| `euclidean` | 0 to infinity | Lower = more similar | Spatial/numeric data |
| `dotproduct` | -infinity to infinity | Higher = more similar | Normalized vectors |

## Consistency Levels --- Quick Reference

| Level | RU Cost (Read) | Multi-Region Write | AI Use Case |
|-------|---------------|-------------------|-------------|
| Strong | 2x | Not available | Financial AI (rare) |
| Bounded Staleness | 2x | Yes | Multi-region RAG with ordering |
| **Session (default)** | **1x** | **Yes** | **Most AI apps, chat, RAG** |
| Consistent Prefix | 1x | Yes | Event-sourced AI pipelines |
| Eventual | 1x | Yes | Analytics, recommendation caches |

## Throughput Models

| Model | Min RU/s | Scaling | Best For |
|-------|---------|---------|----------|
| Provisioned | 400 | Manual | Predictable workloads |
| Autoscale | 10% of max | 10%-100% | Variable RAG patterns |
| Serverless | N/A | Burst to 5,000 | Dev/test only |

## RU Cost Estimates

| Operation | ~RU Cost |
|-----------|---------|
| Point read (1 KB) | 1 |
| Write (1 KB, no embedding) | 5-6 |
| Write (with 1536-dim embedding) | 10-20 |
| Single-partition query | ~3 |
| Vector search (10 results, diskANN) | 10-50 |

## Vector Search SQL Syntax

```sql
-- Basic vector search
SELECT TOP 10 c.id, c.text,
  VectorDistance(c.embedding, @queryVector) AS score
FROM c
ORDER BY VectorDistance(c.embedding, @queryVector)

-- Filtered vector search (single partition)
SELECT TOP 5 c.id, c.text, c.source,
  VectorDistance(c.embedding, @queryVector) AS score
FROM c
WHERE c.tenantId = @tenantId AND c.documentType = 'technical'
ORDER BY VectorDistance(c.embedding, @queryVector)
```

## Vector Embedding Policy JSON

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

## Vector Indexing Policy JSON

```json
{
  "indexingMode": "consistent",
  "automatic": true,
  "includedPaths": [
    { "path": "/tenantId/?" },
    { "path": "/documentType/?" }
  ],
  "excludedPaths": [{ "path": "/*" }],
  "vectorIndexes": [
    { "path": "/embedding", "type": "diskANN" }
  ]
}
```

## Key Item Limits

| Limit | Value |
|-------|-------|
| Max item size | 2 MB |
| Max logical partition size | 20 GB |
| Max RU/s per physical partition | 10,000 |
| Max accounts per subscription | 50 |
| Hierarchical partition key levels | 3 |

## Common Exam Gotchas

1. **DiskANN is recommended for production RAG** --- flat is only for small datasets or exact-match requirements.
2. **Exclude embedding paths from regular indexing** --- otherwise write RU costs increase significantly.
3. **Vector policy is set at container creation** --- changing it requires creating a new container.
4. **Session consistency is the default** and is the best choice for most AI chat/RAG workloads.
5. **Strong consistency is not available** with multi-region writes.
6. **Point reads are 1 RU** for 1 KB --- always cheaper than queries or vector searches.
7. **Change feed does not capture deletes** --- use soft-delete pattern for AI index synchronization.
8. **Lease container for change feed must have partition key `/id`**.
9. **Cross-partition vector searches cost more RUs** --- design partition keys to scope most searches.
10. **Serverless mode is single-region only** --- not suitable for production AI applications requiring global distribution.

### Step 1.4: Write `02-cosmos-db/01-cosmos-nosql-ai/practice-questions.md`

- [ ] Write `02-cosmos-db/01-cosmos-nosql-ai/practice-questions.md` with the following content:

```markdown
# Practice Questions --- Cosmos DB for NoSQL with AI Focus

## Question 1 --- Vector Index Type Selection

You are building a RAG application that stores 2 million document embeddings in Cosmos DB for NoSQL. The application requires sub-100ms vector search latency in production. Which vector index type should you configure?

- A) flat
- B) quantizedFlat
- C) diskANN
- D) invertedFlat

<details>
<summary>Answer</summary>

**C) diskANN**

DiskANN is the recommended vector index type for large production datasets. It uses disk-based approximate nearest neighbor search that scales to billions of vectors while maintaining low latency. Flat indexes provide exact results but are too slow for 2 million items. QuantizedFlat compresses vectors but does not match DiskANN's latency for large datasets. InvertedFlat does not exist as a Cosmos DB index type.

</details>

---

## Question 2 --- Embedding Storage Design

You are designing a Cosmos DB container to store document chunks with embeddings for a multi-tenant RAG application. Each tenant has approximately 50,000 document chunks. What is the best partition key?

- A) `/id`
- B) `/tenantId`
- C) `/embedding`
- D) `/chunkIndex`

<details>
<summary>Answer</summary>

**B) `/tenantId`**

Partitioning by `/tenantId` groups all document chunks for a tenant in the same logical partition, enabling efficient single-partition vector searches scoped to a tenant. Using `/id` would create one item per partition, making every query cross-partition. Embedding arrays cannot be used as partition keys. `/chunkIndex` has low cardinality and does not align with the query pattern.

</details>

---

## Question 3 --- Vector Indexing Policy

You configure a Cosmos DB container with a vector index on the `/embedding` path. After deploying, you notice that write RU costs are significantly higher than expected. What is the most likely cause?

- A) The vector index type is set to diskANN
- B) The embedding path is included in both the vector index and the regular indexing policy
- C) The consistency level is set to Session
- D) The container is using autoscale throughput

<details>
<summary>Answer</summary>

**B) The embedding path is included in both the vector index and the regular indexing policy**

If the embedding path is not excluded from the regular indexing policy (`excludedPaths`), Cosmos DB indexes the embedding array as a regular property in addition to the vector index. This doubles the indexing work on writes. The correct approach is to add `/embedding/*` to `excludedPaths` and define it only in `vectorIndexes`. DiskANN, Session consistency, and autoscale do not cause unexpectedly high write RUs.

</details>

---

## Question 4 --- Consistency Level for AI Chat

You are building an AI chat application where each user interacts within their own session. Users must see their own messages immediately, but it is acceptable for other users to see slightly stale data. Which consistency level should you use?

- A) Strong
- B) Bounded Staleness
- C) Session
- D) Eventual

<details>
<summary>Answer</summary>

**C) Session**

Session consistency guarantees read-your-own-writes within a client session, which is exactly what the scenario requires. Each user sees their own messages immediately, while cross-session reads may lag slightly. Strong consistency would work but is unnecessarily expensive (2x read RUs) and not available with multi-region writes. Eventual consistency does not guarantee the user sees their own writes.

</details>

---

## Question 5 --- Change Feed for Embedding Pipeline

You have a Cosmos DB container that stores raw documents. When a new document is inserted, you need to generate an embedding using Azure OpenAI and store the enriched document back. What is the simplest approach?

- A) Use a stored procedure that calls Azure OpenAI on insert
- B) Use a Cosmos DB change feed trigger in Azure Functions
- C) Poll the container for new items using a timer trigger
- D) Use a Cosmos DB pre-trigger to generate the embedding

<details>
<summary>Answer</summary>

**B) Use a Cosmos DB change feed trigger in Azure Functions**

The Azure Functions Cosmos DB trigger uses the change feed to automatically detect inserts and updates, making it the simplest approach for event-driven embedding generation. Stored procedures run JavaScript on the server and cannot make external HTTP calls to Azure OpenAI. Pre-triggers also run server-side and cannot call external services. Polling with a timer trigger would work but is less efficient and more complex than the change feed approach.

</details>

---

## Question 6 --- Vector Distance Function

You are storing text embeddings generated by Azure OpenAI's text-embedding-ada-002 model. Which distance function should you configure in the vector embedding policy?

- A) euclidean
- B) cosine
- C) dotproduct
- D) hamming

<details>
<summary>Answer</summary>

**B) cosine**

Cosine distance is the standard distance function for text embeddings produced by OpenAI models. It measures the angle between vectors, making it robust to differences in vector magnitude. Euclidean distance measures absolute distance and is more common for spatial data. Dot product requires normalized vectors. Hamming distance is for binary vectors and is not supported by Cosmos DB.

</details>

---

## Question 7 --- RU Cost Comparison

Which operation consumes the fewest Request Units in Cosmos DB for NoSQL?

- A) A vector search returning 10 results from a diskANN index
- B) A point read of a 1 KB item by ID and partition key
- C) A single-partition SQL query returning 5 items
- D) Writing an item with a 1536-dimension embedding

<details>
<summary>Answer</summary>

**B) A point read of a 1 KB item by ID and partition key**

A point read of a 1 KB item costs exactly 1 RU, which is the lowest-cost operation in Cosmos DB. Vector searches typically cost 10-50 RUs. Single-partition queries cost approximately 3+ RUs. Writing an item with an embedding costs 10-20 RUs due to vector index updates.

</details>

---

## Question 8 --- Multi-Region Vector Search

You deploy a Cosmos DB account with multi-region writes to serve a global AI application. You need strong consistency for financial transactions processed by the AI. What is the limitation?

- A) Vector search is not available in multi-region accounts
- B) Strong consistency is not available with multi-region writes
- C) DiskANN indexes are not replicated across regions
- D) Change feed does not work with multi-region writes

<details>
<summary>Answer</summary>

**B) Strong consistency is not available with multi-region writes**

Strong consistency requires a single write region to guarantee linearizability. When multi-region writes are enabled, the strongest available consistency level is Bounded Staleness. Vector search, DiskANN indexes, and change feed all work correctly with multi-region configurations.

</details>

---

## Question 9 --- AI Agent Memory Design

You are building an AI agent that stores conversation history in Cosmos DB. Each conversation session should automatically expire after 24 hours unless the user bookmarks it. How should you configure this?

- A) Set container `DefaultTimeToLive` to 86400 and set `ttl: -1` on bookmarked items
- B) Set container `DefaultTimeToLive` to -1 and set `ttl: 86400` on all items
- C) Use a timer-triggered Azure Function to delete expired sessions
- D) Set the consistency level to Eventual to auto-expire old data

<details>
<summary>Answer</summary>

**A) Set container `DefaultTimeToLive` to 86400 and set `ttl: -1` on bookmarked items**

Setting `DefaultTimeToLive` to 86400 (24 hours in seconds) makes all items expire after 24 hours by default. Setting `ttl: -1` on individual bookmarked items overrides the default and prevents those items from expiring. Option B would not expire any items by default (container TTL of -1 means TTL is enabled but no default expiration). A timer function is unnecessary complexity. Consistency levels have nothing to do with data expiration.

</details>

---

## Question 10 --- Container Creation with Vector Policy

You need to create a Cosmos DB container that supports vector search with 1536-dimension embeddings. When must the vector embedding policy be configured?

- A) It can be added at any time after container creation
- B) It must be configured at container creation time
- C) It is automatically inferred from the first item inserted
- D) It is configured at the database level, not the container level

<details>
<summary>Answer</summary>

**B) It must be configured at container creation time**

The vector embedding policy (including dimensions, data type, and distance function) must be specified when creating the container. It cannot be changed after creation --- modifying it requires creating a new container and migrating data. It is not inferred from data and is a container-level setting, not a database-level one.

</details>
```

### Step 1.5: Write `02-cosmos-db/01-cosmos-nosql-ai/hands-on-lab.md`

- [ ] Write `02-cosmos-db/01-cosmos-nosql-ai/hands-on-lab.md` with the following content:

```markdown
# Hands-On Lab --- Cosmos DB for NoSQL with AI Focus

## Prerequisites

- An active Azure subscription
- Azure CLI installed and configured (`az login`)
- .NET 8 SDK installed
- A terminal (bash, zsh, or PowerShell)

### Initial Setup

```bash
# Set variables used across all labs
RESOURCE_GROUP="ai200-cosmos-lab"
LOCATION="eastus"
ACCOUNT_NAME="ai200cosmos$RANDOM"

# Create the resource group
az group create --name $RESOURCE_GROUP --location $LOCATION
```

**Expected output:**
```json
{
  "id": "/subscriptions/.../resourceGroups/ai200-cosmos-lab",
  "location": "eastus",
  "name": "ai200-cosmos-lab",
  "properties": {
    "provisioningState": "Succeeded"
  }
}
```

---

## Lab 1: Create a Cosmos DB Account with Vector Search Support

### Objective

Create a Cosmos DB for NoSQL account, database, and container configured for vector search with DiskANN indexing.

### Step 1.1: Create the Cosmos DB Account

```bash
az cosmosdb create \
  --name $ACCOUNT_NAME \
  --resource-group $RESOURCE_GROUP \
  --default-consistency-level Session \
  --locations regionName=$LOCATION failoverPriority=0 \
  --capabilities EnableNoSQLVectorSearch
```

**Expected output (truncated):**
```json
{
  "name": "ai200cosmos12345",
  "kind": "GlobalDocumentDB",
  "location": "East US",
  "properties": {
    "consistencyPolicy": {
      "defaultConsistencyLevel": "Session"
    },
    "provisioningState": "Succeeded"
  }
}
```

### Step 1.2: Create the Database

```bash
az cosmosdb sql database create \
  --account-name $ACCOUNT_NAME \
  --resource-group $RESOURCE_GROUP \
  --name EmbeddingsDB \
  --max-throughput 4000
```

### Step 1.3: Create a .NET Console App for Container Setup

The vector embedding policy requires the SDK (not CLI) to configure.

```bash
mkdir -p /tmp/cosmos-vector-lab && cd /tmp/cosmos-vector-lab
dotnet new console -n CosmosVectorLab
cd CosmosVectorLab
dotnet add package Microsoft.Azure.Cosmos --version 3.41.0
```

### Step 1.4: Create the Container with Vector Policy

Replace the contents of `Program.cs`:

```csharp
using Microsoft.Azure.Cosmos;

// Get connection string from: az cosmosdb keys list --name <account> --resource-group <rg> --type connection-strings
string connectionString = Environment.GetEnvironmentVariable("COSMOS_CONNECTION")
    ?? throw new InvalidOperationException("Set COSMOS_CONNECTION environment variable");

using var client = new CosmosClient(connectionString);
Database database = client.GetDatabase("EmbeddingsDB");

var containerProperties = new ContainerProperties("Embeddings", "/tenantId")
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
        VectorIndexes = { new VectorIndexPath { Path = "/embedding", Type = VectorIndexType.DiskANN } },
        IncludedPaths = { new IncludedPath { Path = "/tenantId/?" }, new IncludedPath { Path = "/documentType/?" } },
        ExcludedPaths = { new ExcludedPath { Path = "/*" } }
    }
};

Container container = await database.CreateContainerIfNotExistsAsync(containerProperties, throughput: 1000);
Console.WriteLine($"Container created: {container.Id}");
```

```bash
# Set connection string and run
COSMOS_CONNECTION=$(az cosmosdb keys list --name $ACCOUNT_NAME \
  --resource-group $RESOURCE_GROUP --type connection-strings \
  --query "connectionStrings[0].connectionString" -o tsv)

export COSMOS_CONNECTION
dotnet run
```

**Expected output:**
```
Container created: Embeddings
```

---

## Lab 2: Insert Documents with Embeddings and Perform Vector Search

### Objective

Insert sample documents with mock embeddings and execute vector similarity searches.

### Step 2.1: Add Sample Documents

Update `Program.cs` to add document insertion after container creation:

```csharp
// After container creation from Lab 1...
Container container = client.GetContainer("EmbeddingsDB", "Embeddings");

// Insert sample documents with mock embeddings (1536 dimensions)
var random = new Random(42);
float[] GenerateMockEmbedding() => Enumerable.Range(0, 1536).Select(_ => (float)(random.NextDouble() * 2 - 1)).ToArray();

var documents = new[]
{
    new { id = "doc-001", tenantId = "tenant-A", text = "Azure Functions supports HTTP, timer, and queue triggers", documentType = "technical", embedding = GenerateMockEmbedding() },
    new { id = "doc-002", tenantId = "tenant-A", text = "Cosmos DB provides five consistency levels from strong to eventual", documentType = "technical", embedding = GenerateMockEmbedding() },
    new { id = "doc-003", tenantId = "tenant-A", text = "Azure Blob Storage offers hot, cool, cold, and archive tiers", documentType = "technical", embedding = GenerateMockEmbedding() },
    new { id = "doc-004", tenantId = "tenant-B", text = "Service Bus supports queues, topics, and sessions", documentType = "technical", embedding = GenerateMockEmbedding() },
    new { id = "doc-005", tenantId = "tenant-A", text = "Event Grid uses a publish-subscribe model for event routing", documentType = "technical", embedding = GenerateMockEmbedding() },
};

foreach (var doc in documents)
{
    var response = await container.UpsertItemAsync(doc, new PartitionKey(doc.tenantId));
    Console.WriteLine($"Inserted {doc.id} - RU charge: {response.RequestCharge:F2}");
}
```

**Expected output:**
```
Inserted doc-001 - RU charge: 15.24
Inserted doc-002 - RU charge: 15.18
Inserted doc-003 - RU charge: 15.31
Inserted doc-004 - RU charge: 15.22
Inserted doc-005 - RU charge: 15.19
```

### Step 2.2: Perform a Vector Search

Add the following after the document insertion code:

```csharp
// Perform vector search within tenant-A
float[] queryEmbedding = GenerateMockEmbedding();

var query = new QueryDefinition(
    "SELECT TOP 3 c.id, c.text, VectorDistance(c.embedding, @embedding) AS score " +
    "FROM c WHERE c.tenantId = @tenantId ORDER BY VectorDistance(c.embedding, @embedding)")
    .WithParameter("@embedding", queryEmbedding)
    .WithParameter("@tenantId", "tenant-A");

Console.WriteLine("\n--- Vector Search Results (tenant-A) ---");
using var iterator = container.GetItemQueryIterator<dynamic>(query);
while (iterator.HasMoreResults)
{
    var response = await iterator.ReadNextAsync();
    Console.WriteLine($"Query RU charge: {response.RequestCharge:F2}");
    foreach (var item in response)
    {
        Console.WriteLine($"  {item.id}: score={item.score:F4} - {item.text}");
    }
}
```

**Expected output (scores will vary):**
```
--- Vector Search Results (tenant-A) ---
Query RU charge: 12.45
  doc-003: score=0.1234 - Azure Blob Storage offers hot, cool, cold, and archive tiers
  doc-001: score=0.2345 - Azure Functions supports HTTP, timer, and queue triggers
  doc-002: score=0.3456 - Cosmos DB provides five consistency levels from strong to eventual
```

### Step 2.3: Compare RU Costs --- Point Read vs Vector Search

```csharp
// Point read (most efficient)
var pointReadResponse = await container.ReadItemAsync<dynamic>("doc-001", new PartitionKey("tenant-A"));
Console.WriteLine($"\nPoint read RU charge: {pointReadResponse.RequestCharge:F2}");

// Single-partition query (no vector)
var simpleQuery = new QueryDefinition("SELECT c.id, c.text FROM c WHERE c.tenantId = @tenantId")
    .WithParameter("@tenantId", "tenant-A");

using var simpleIterator = container.GetItemQueryIterator<dynamic>(simpleQuery);
var simpleResponse = await simpleIterator.ReadNextAsync();
Console.WriteLine($"Simple query RU charge: {simpleResponse.RequestCharge:F2}");
Console.WriteLine($"Vector search RU charge: see above");
```

**Expected output:**
```
Point read RU charge: 1.00
Simple query RU charge: 2.89
Vector search RU charge: see above
```

---

## Cleanup

```bash
# Delete the resource group (removes all resources)
az group delete --name $RESOURCE_GROUP --yes --no-wait

# Clean up local files
rm -rf /tmp/cosmos-vector-lab

echo "Cleanup initiated. Resource group deletion runs in the background."
```

---

## Lab Summary

| Lab | Key Skills Practiced |
|-----|---------------------|
| Lab 1 | Cosmos DB account creation, vector embedding policy, DiskANN index configuration |
| Lab 2 | Embedding storage, vector similarity search, RU cost comparison across operation types |
```

### Step 1.6: Write `02-cosmos-db/01-cosmos-nosql-ai/code-examples/VectorSearchExample.cs`

- [ ] Create directory `02-cosmos-db/01-cosmos-nosql-ai/code-examples/` if it does not exist and write `VectorSearchExample.cs`:

```csharp
// VectorSearchExample.cs
// Demonstrates Cosmos DB vector search patterns for RAG applications

using Microsoft.Azure.Cosmos;

namespace CosmosVectorSearch;

/// <summary>
/// Document model with embedding vector for RAG retrieval
/// </summary>
public record EmbeddingDocument(
    string Id,
    string TenantId,
    string Text,
    string Source,
    string DocumentType,
    float[] Embedding,
    DocumentMetadata Metadata);

public record DocumentMetadata(
    DateTime CreatedAt,
    int TokenCount);

public record SearchResult(
    string Id,
    string Text,
    string Source,
    double Score);

public class VectorSearchService : IDisposable
{
    private readonly CosmosClient _client;
    private readonly Container _container;

    public VectorSearchService(string connectionString, string databaseName, string containerName)
    {
        // Singleton pattern: create one CosmosClient per application
        _client = new CosmosClient(connectionString, new CosmosClientOptions
        {
            ConnectionMode = ConnectionMode.Direct,  // Recommended for lowest latency
            ConsistencyLevel = ConsistencyLevel.Session
        });
        _container = _client.GetContainer(databaseName, containerName);
    }

    /// <summary>
    /// Creates a container with vector search support (DiskANN index, cosine distance)
    /// Must be called once during setup --- vector policy cannot be changed after creation
    /// </summary>
    public async Task<Container> CreateVectorContainerAsync(string databaseName, string containerName)
    {
        Database database = _client.GetDatabase(databaseName);

        var properties = new ContainerProperties(containerName, "/tenantId")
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
                VectorIndexes =
                {
                    new VectorIndexPath { Path = "/embedding", Type = VectorIndexType.DiskANN }
                },
                // Only index properties used in WHERE filters
                IncludedPaths =
                {
                    new IncludedPath { Path = "/tenantId/?" },
                    new IncludedPath { Path = "/documentType/?" },
                    new IncludedPath { Path = "/source/?" }
                },
                // Exclude everything else to minimize write RU cost
                ExcludedPaths = { new ExcludedPath { Path = "/*" } }
            }
        };

        return await database.CreateContainerIfNotExistsAsync(properties, throughput: 1000);
    }

    /// <summary>
    /// Upsert a document with its embedding vector
    /// </summary>
    public async Task<double> UpsertDocumentAsync(EmbeddingDocument document)
    {
        var response = await _container.UpsertItemAsync(document, new PartitionKey(document.TenantId));
        return response.RequestCharge;
    }

    /// <summary>
    /// Perform vector similarity search within a tenant's documents
    /// </summary>
    public async Task<List<SearchResult>> VectorSearchAsync(
        string tenantId, float[] queryEmbedding, int topN = 10)
    {
        var query = new QueryDefinition(
            "SELECT TOP @topN c.id, c.text, c.source, " +
            "VectorDistance(c.embedding, @embedding) AS score " +
            "FROM c WHERE c.tenantId = @tenantId " +
            "ORDER BY VectorDistance(c.embedding, @embedding)")
            .WithParameter("@topN", topN)
            .WithParameter("@embedding", queryEmbedding)
            .WithParameter("@tenantId", tenantId);

        var results = new List<SearchResult>();
        using var iterator = _container.GetItemQueryIterator<SearchResult>(query);

        while (iterator.HasMoreResults)
        {
            var response = await iterator.ReadNextAsync();
            results.AddRange(response);
        }

        return results;
    }

    /// <summary>
    /// Filtered vector search --- scope to specific document types
    /// </summary>
    public async Task<List<SearchResult>> FilteredVectorSearchAsync(
        string tenantId, string documentType, float[] queryEmbedding, int topN = 5)
    {
        var query = new QueryDefinition(
            "SELECT TOP @topN c.id, c.text, c.source, " +
            "VectorDistance(c.embedding, @embedding) AS score " +
            "FROM c WHERE c.tenantId = @tenantId AND c.documentType = @docType " +
            "ORDER BY VectorDistance(c.embedding, @embedding)")
            .WithParameter("@topN", topN)
            .WithParameter("@embedding", queryEmbedding)
            .WithParameter("@tenantId", tenantId)
            .WithParameter("@docType", documentType);

        var results = new List<SearchResult>();
        using var iterator = _container.GetItemQueryIterator<SearchResult>(query);

        while (iterator.HasMoreResults)
        {
            var response = await iterator.ReadNextAsync();
            results.AddRange(response);
        }

        return results;
    }

    /// <summary>
    /// Point read --- most efficient retrieval (1 RU for 1 KB item)
    /// Use after vector search returns IDs to fetch full documents
    /// </summary>
    public async Task<EmbeddingDocument?> GetDocumentByIdAsync(string id, string tenantId)
    {
        try
        {
            var response = await _container.ReadItemAsync<EmbeddingDocument>(
                id, new PartitionKey(tenantId));
            return response.Resource;
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public void Dispose() => _client.Dispose();
}
```

### Step 1.7: Commit Cosmos DB AI reshape

- [ ] Stage and commit all files in `02-cosmos-db/01-cosmos-nosql-ai/`:
  ```
  git add 02-cosmos-db/01-cosmos-nosql-ai/
  git commit -m "Reshape Cosmos DB content for AI/vector search focus (AI-200 chunk 4)"
  ```
