# AI-200 Migration --- Chunk 4: Reshaped Content (Learning Paths 2 + 5 + 7)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Reshape Cosmos DB for AI/vector focus, update backend services (dead-letter, CloudEvents, managed identity), create OpenTelemetry content, and reshape App Insights into KQL/Workbooks depth.

**Architecture:** One new topic (OpenTelemetry) gets full 5-file treatment. Five existing topics get significant content updates --- reshaping means rewriting notes.md and updating all other files to match. All C# for code examples.

**Tech Stack:** Markdown, C#, KQL, Azure CLI

**Dependencies:** Chunk 1 (Foundation) must be completed first --- it migrates existing content to new locations.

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
```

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

---

## Task 2: Service Bus Dead-Letter Queue Update

### Context
Add dead-letter queue patterns to the existing content in `05-backend-services/01-service-bus/`. The existing files already contain Service Bus fundamentals. We are adding depth on DLQ inspection, reprocessing, monitoring, ForwardDeadLetteredMessagesTo, and poison message handling.

### Step 2.1: Append dead-letter sections to `05-backend-services/01-service-bus/notes.md`

- [ ] Append the following section at the end of `05-backend-services/01-service-bus/notes.md` (before any final "Key Points for the Exam" section, or at the end of the file):

```markdown

---

## Dead-Letter Queue Patterns (AI-200 Addition)

### Dead-Letter Queue (DLQ) Architecture

Every Service Bus queue and subscription has an associated dead-letter sub-queue. Dead-lettered messages are stored separately and can be inspected, reprocessed, or discarded.

```
Main Queue/Subscription
  |
  +-- Messages flow in
  |
  +-- Processing failure / TTL expiration / filter exception
  |
  +-- Dead-Letter Sub-Queue ($deadletterqueue)
        |
        +-- DeadLetterReason property
        +-- DeadLetterErrorDescription property
        +-- Original message properties preserved
```

### Dead-Letter Reasons

| Reason | Trigger | Configuration |
|--------|---------|--------------|
| **MaxDeliveryCountExceeded** | Message abandoned/unlocked more than MaxDeliveryCount times | Queue property: `MaxDeliveryCount` (default: 10) |
| **TTLExpiredException** | Message TimeToLive expired | Queue property: `EnableDeadLetteringOnMessageExpiration` must be `true` |
| **HeaderSizeExceeded** | Message headers exceed 64 KB limit | N/A --- automatic |
| **FilterEvaluationException** | Subscription filter throws an error evaluating the message | N/A --- automatic for topic subscriptions |
| **Application dead-lettering** | Code explicitly calls `DeadLetterAsync()` with custom reason | Application code decision |

**Exam tip:** Dead-lettering on TTL expiration is **not enabled by default**. You must set `EnableDeadLetteringOnMessageExpiration = true` on the queue or subscription. Without this, expired messages are simply discarded.

### DLQ Message Properties

Dead-lettered messages retain all original properties plus:

| Property | Description |
|----------|-------------|
| `DeadLetterReason` | Why the message was dead-lettered (e.g., "MaxDeliveryCountExceeded") |
| `DeadLetterErrorDescription` | Additional error details |
| `DeadLetterSource` | The original entity path (e.g., "myqueue" or "mytopic/subscriptions/mysub") |
| `EnqueuedTimeUtc` | Original enqueue time (preserved) |
| `SequenceNumber` | Original sequence number (preserved) |

### DLQ Paths

| Entity | DLQ Path |
|--------|----------|
| Queue | `<queue-name>/$deadletterqueue` |
| Subscription | `<topic-name>/subscriptions/<subscription-name>/$deadletterqueue` |

### ForwardDeadLetteredMessagesTo

Automatically forward dead-lettered messages from one entity to another queue or topic:

```csharp
// Set up auto-forwarding of dead-lettered messages to a central DLQ processing queue
var options = new CreateQueueOptions("order-queue")
{
    ForwardDeadLetteredMessagesTo = "dlq-processing-queue",
    MaxDeliveryCount = 5
};
```

**Key constraints:**
- Source and destination must be in the **same namespace**
- The destination entity must exist before configuring forwarding
- Creates a centralized dead-letter processing pattern --- all DLQ messages from multiple queues flow to one processing queue

### Inspecting Dead-Letter Messages

```csharp
// Create a receiver for the dead-letter sub-queue
var client = new ServiceBusClient(connectionString);
var dlqReceiver = client.CreateReceiver("order-queue",
    new ServiceBusReceiverOptions { SubQueue = SubQueue.DeadLetter });

// Peek at dead-letter messages without removing them
var peekedMessages = await dlqReceiver.PeekMessagesAsync(maxMessages: 10);

foreach (var msg in peekedMessages)
{
    Console.WriteLine($"MessageId: {msg.MessageId}");
    Console.WriteLine($"DeadLetterReason: {msg.DeadLetterReason}");
    Console.WriteLine($"DeadLetterErrorDescription: {msg.DeadLetterErrorDescription}");
    Console.WriteLine($"DeadLetterSource: {msg.DeadLetterSource}");
    Console.WriteLine($"Original EnqueuedTime: {msg.EnqueuedTime}");
    Console.WriteLine($"Body: {msg.Body}");
    Console.WriteLine("---");
}
```

### Reprocessing Dead-Letter Messages

Pattern: Read from DLQ, fix the issue, re-send to the original queue.

```csharp
var dlqReceiver = client.CreateReceiver("order-queue",
    new ServiceBusReceiverOptions { SubQueue = SubQueue.DeadLetter });
var sender = client.CreateSender("order-queue");

// Receive and reprocess dead-lettered messages
var dlqMessage = await dlqReceiver.ReceiveMessageAsync(TimeSpan.FromSeconds(5));
if (dlqMessage != null)
{
    // Create a new message with the original body (cannot re-send the received message directly)
    var reprocessedMessage = new ServiceBusMessage(dlqMessage.Body)
    {
        MessageId = dlqMessage.MessageId,
        ContentType = dlqMessage.ContentType,
        Subject = dlqMessage.Subject,
        CorrelationId = dlqMessage.CorrelationId
    };

    // Copy application properties
    foreach (var prop in dlqMessage.ApplicationProperties)
    {
        reprocessedMessage.ApplicationProperties.Add(prop.Key, prop.Value);
    }

    // Re-send to the original queue
    await sender.SendMessageAsync(reprocessedMessage);

    // Complete the DLQ message (removes it from the DLQ)
    await dlqReceiver.CompleteAsync(dlqMessage);

    Console.WriteLine($"Reprocessed message {dlqMessage.MessageId}");
}
```

### Poison Message Handling Strategy

1. **Set appropriate MaxDeliveryCount** --- balance between retry tolerance and fast failure detection (default: 10, common production: 3-5)
2. **Enable dead-lettering on TTL expiration** for queues with time-sensitive messages
3. **Use ForwardDeadLetteredMessagesTo** to centralize DLQ processing across multiple queues
4. **Monitor DLQ depth** with Azure Monitor metrics (`DeadletteredMessages` metric)
5. **Alert on DLQ messages** --- create a metric alert when `DeadletteredMessages > 0`
6. **Implement a DLQ processor** --- a background service or Azure Function that inspects, logs, and either reprocesses or archives dead-lettered messages

### Monitoring Dead-Letter Queues

```bash
# Check dead-letter message count via CLI
az servicebus queue show --resource-group myRG \
  --namespace-name mySBNamespace --name order-queue \
  --query "countDetails.deadLetterMessageCount"

# Monitor with Azure Monitor metric
# Metric: DeadletteredMessages (on the queue entity)
# Aggregation: Total
# Alert threshold: > 0
```
```

### Step 2.2: Append DLQ commands to `05-backend-services/01-service-bus/cheat-sheet.md`

- [ ] Append the following section at the end of `05-backend-services/01-service-bus/cheat-sheet.md`:

```markdown

---

## Dead-Letter Queue --- Quick Reference

### CLI Commands

```bash
# Check dead-letter count on a queue
az servicebus queue show --resource-group myRG \
  --namespace-name myNS --name myqueue \
  --query "countDetails.deadLetterMessageCount"

# Check dead-letter count on a subscription
az servicebus topic subscription show --resource-group myRG \
  --namespace-name myNS --topic-name mytopic --name mysub \
  --query "countDetails.deadLetterMessageCount"

# Create a queue with dead-letter on expiration and custom MaxDeliveryCount
az servicebus queue create --resource-group myRG \
  --namespace-name myNS --name myqueue \
  --dead-letter-on-filter-exceptions true \
  --enable-dead-lettering-on-message-expiration true \
  --max-delivery-count 5

# Create a queue with ForwardDeadLetteredMessagesTo
az servicebus queue create --resource-group myRG \
  --namespace-name myNS --name myqueue \
  --forward-dead-lettered-messages-to dlq-processor-queue
```

### DLQ Paths

| Entity | DLQ Path |
|--------|----------|
| Queue | `<queue>/$deadletterqueue` |
| Subscription | `<topic>/subscriptions/<sub>/$deadletterqueue` |

### DLQ Properties on Dead-Lettered Messages

| Property | Description |
|----------|-------------|
| `DeadLetterReason` | Reason string (e.g., "MaxDeliveryCountExceeded") |
| `DeadLetterErrorDescription` | Error details |
| `DeadLetterSource` | Original queue/subscription path |

### DLQ Gotchas

1. **DLQ messages do NOT expire** --- they stay until explicitly consumed or the namespace is deleted.
2. **Dead-lettering on TTL expiration must be enabled explicitly** --- `EnableDeadLetteringOnMessageExpiration = true`.
3. **ForwardDeadLetteredMessagesTo** requires source and destination in the **same namespace**.
4. **MaxDeliveryCount default is 10** --- consider lowering to 3-5 for faster failure detection.
5. **You cannot re-send a received DLQ message directly** --- create a new `ServiceBusMessage` from the body and properties.
```

### Step 2.3: Append DLQ questions to `05-backend-services/01-service-bus/practice-questions.md`

- [ ] Append the following questions at the end of `05-backend-services/01-service-bus/practice-questions.md`:

```markdown

---

## Question (DLQ-1) --- Dead-Letter on Expiration

You have a Service Bus queue with a default message TTL of 5 minutes. Messages that expire should be moved to the dead-letter queue for investigation. After deploying, you discover expired messages are being discarded instead. What is the issue?

- A) The queue tier is Basic, which does not support dead-lettering
- B) EnableDeadLetteringOnMessageExpiration is not set to true
- C) The dead-letter queue has not been created manually
- D) The MaxDeliveryCount is set too high

<details>
<summary>Answer</summary>

**B) EnableDeadLetteringOnMessageExpiration is not set to true**

Dead-lettering on TTL expiration is not enabled by default. You must explicitly set `EnableDeadLetteringOnMessageExpiration = true` on the queue. Without this setting, expired messages are simply discarded. The dead-letter sub-queue is created automatically (no manual creation needed). MaxDeliveryCount affects abandon-based dead-lettering, not TTL-based.

</details>

---

## Question (DLQ-2) --- ForwardDeadLetteredMessagesTo

You want to centralize dead-letter processing by forwarding DLQ messages from multiple queues to a single processing queue. Which constraint applies?

- A) The processing queue must be in a different namespace for isolation
- B) The source queue and destination must be in the same namespace
- C) ForwardDeadLetteredMessagesTo only works with topics, not queues
- D) The feature requires Premium tier

<details>
<summary>Answer</summary>

**B) The source queue and destination must be in the same namespace**

`ForwardDeadLetteredMessagesTo` requires the source and destination entities to be in the same Service Bus namespace. It works with both queues and subscriptions as sources, and queues or topics as destinations. It is available on Standard and Premium tiers.

</details>

---

## Question (DLQ-3) --- DLQ Message Lifetime

A message is moved to the dead-letter queue after exceeding MaxDeliveryCount. How long does the message remain in the dead-letter queue?

- A) It expires after the original message TTL
- B) It expires after the queue's default TTL
- C) It remains indefinitely until explicitly consumed or deleted
- D) It expires after 14 days

<details>
<summary>Answer</summary>

**C) It remains indefinitely until explicitly consumed or deleted**

Messages in the dead-letter queue do not expire. They remain there until an application reads and completes them, or until the namespace is deleted. This is important for monitoring --- unprocessed DLQ messages accumulate and should be actively managed.

</details>
```

### Step 2.4: Append DLQ lab to `05-backend-services/01-service-bus/hands-on-lab.md`

- [ ] Append the following lab section at the end of `05-backend-services/01-service-bus/hands-on-lab.md` (before any Cleanup section):

```markdown

---

## Lab: Dead-Letter Queue Inspection and Reprocessing

### Objective

Trigger dead-lettering by exceeding MaxDeliveryCount, inspect the dead-lettered message, and reprocess it.

### Step DLQ.1: Create a Queue with Low MaxDeliveryCount

```bash
az servicebus queue create --resource-group $RESOURCE_GROUP \
  --namespace-name $SB_NAMESPACE --name dlq-demo-queue \
  --max-delivery-count 3 \
  --enable-dead-lettering-on-message-expiration true
```

### Step DLQ.2: Send a Test Message

```bash
az servicebus queue send --resource-group $RESOURCE_GROUP \
  --namespace-name $SB_NAMESPACE --queue-name dlq-demo-queue \
  --body "Test message for DLQ demo"
```

### Step DLQ.3: Abandon the Message 3 Times (Triggers DLQ)

```csharp
var client = new ServiceBusClient(connectionString);
var receiver = client.CreateReceiver("dlq-demo-queue");

// Abandon 3 times to trigger dead-lettering (MaxDeliveryCount = 3)
for (int i = 1; i <= 3; i++)
{
    var msg = await receiver.ReceiveMessageAsync(TimeSpan.FromSeconds(5));
    if (msg != null)
    {
        await receiver.AbandonMessageAsync(msg);
        Console.WriteLine($"Abandoned attempt {i}, DeliveryCount: {msg.DeliveryCount}");
    }
}
```

**Expected output:**
```
Abandoned attempt 1, DeliveryCount: 1
Abandoned attempt 2, DeliveryCount: 2
Abandoned attempt 3, DeliveryCount: 3
```

### Step DLQ.4: Inspect the Dead-Letter Queue

```csharp
var dlqReceiver = client.CreateReceiver("dlq-demo-queue",
    new ServiceBusReceiverOptions { SubQueue = SubQueue.DeadLetter });

var dlqMsg = await dlqReceiver.PeekMessageAsync();
Console.WriteLine($"Dead-lettered message found:");
Console.WriteLine($"  MessageId: {dlqMsg.MessageId}");
Console.WriteLine($"  DeadLetterReason: {dlqMsg.DeadLetterReason}");
Console.WriteLine($"  Body: {dlqMsg.Body}");
```

**Expected output:**
```
Dead-lettered message found:
  MessageId: <guid>
  DeadLetterReason: MaxDeliveryCountExceeded
  Body: Test message for DLQ demo
```

### Step DLQ.5: Verify DLQ Count via CLI

```bash
az servicebus queue show --resource-group $RESOURCE_GROUP \
  --namespace-name $SB_NAMESPACE --name dlq-demo-queue \
  --query "countDetails.deadLetterMessageCount"
```

**Expected output:**
```
1
```
```

### Step 2.5: Commit Service Bus DLQ update

- [ ] Stage and commit all modified files in `05-backend-services/01-service-bus/`:
  ```
  git add 05-backend-services/01-service-bus/
  git commit -m "Add dead-letter queue patterns to Service Bus content (AI-200 chunk 4)"
  ```

---

## Task 3: Event Grid CloudEvents Update

### Context
Add CloudEvents v1.0 depth to the existing Event Grid content in `05-backend-services/02-event-grid/`. The existing content already has the CloudEvents schema structure. We are adding comparison depth, event domains, and delivery with identity.

### Step 3.1: Append CloudEvents sections to `05-backend-services/02-event-grid/notes.md`

- [ ] Append the following section at the end of `05-backend-services/02-event-grid/notes.md` (before any final summary section):

```markdown

---

## CloudEvents v1.0 Deep Dive (AI-200 Addition)

### CloudEvents Standard

CloudEvents is a specification from the Cloud Native Computing Foundation (CNCF) that provides a common way to describe event data. It is the preferred schema for interoperability across cloud providers and services.

### CloudEvents Required Attributes

Every CloudEvents message MUST contain these attributes:

| Attribute | Type | Description | Example |
|-----------|------|-------------|---------|
| `specversion` | String | CloudEvents spec version (always "1.0") | `"1.0"` |
| `id` | String | Unique identifier for the event | `"A234-1234-1234"` |
| `source` | URI-reference | Context origin of the event | `"/myapp/orders"` |
| `type` | String | Type of event | `"com.myapp.order.created"` |

### CloudEvents Optional Attributes

| Attribute | Type | Description |
|-----------|------|-------------|
| `datacontenttype` | String | Content type of the data (e.g., `"application/json"`) |
| `dataschema` | URI | Schema that the data adheres to |
| `subject` | String | Subject of the event in context of the source |
| `time` | Timestamp | When the event occurred (RFC 3339) |

### CloudEvents vs EventGridEvent Schema Comparison

| Field | CloudEvents | EventGridEvent |
|-------|------------|---------------|
| Schema version | `specversion: "1.0"` | `metadataVersion: "1"` |
| Event identity | `id` | `id` |
| Source/origin | `source` (URI) | `topic` (resource path) |
| Event type | `type` | `eventType` |
| Time | `time` | `eventTime` |
| Subject | `subject` | `subject` |
| Payload | `data` | `data` |
| Content type | `datacontenttype` | N/A (always JSON) |
| Data version | `dataschema` | `dataVersion` |
| Metadata version | N/A (part of spec) | `metadataVersion` |

### Key Differences for the Exam

1. **Source vs topic**: CloudEvents uses `source` (any URI); EventGridEvent uses `topic` (Azure resource path).
2. **Type naming**: CloudEvents encourages reverse-DNS (`com.myapp.order.created`); EventGridEvent uses dot-separated Microsoft format (`Microsoft.Storage.BlobCreated`).
3. **Content type**: CloudEvents includes `datacontenttype`; EventGridEvent assumes JSON.
4. **Extensibility**: CloudEvents supports extension attributes (custom key-value pairs at the top level); EventGridEvent uses `data` for all custom fields.

### Publishing with CloudEvents Schema

When creating a custom topic, specify the input schema:

```bash
# Create a custom topic with CloudEvents input schema
az eventgrid topic create --name my-topic --resource-group myRG \
  --location eastus --input-schema cloudeventschemav1_0
```

Publishing to a CloudEvents topic:

```bash
# Publish a CloudEvents event
curl -X POST "https://my-topic.eastus-1.eventgrid.azure.net/api/events" \
  -H "Content-Type: application/cloudevents+json" \
  -H "aeg-sas-key: <key>" \
  -d '{
    "specversion": "1.0",
    "id": "event-001",
    "source": "/myapp/orders",
    "type": "com.myapp.order.created",
    "time": "2026-01-15T10:00:00Z",
    "datacontenttype": "application/json",
    "data": {
      "orderId": "ORD-123",
      "amount": 99.99
    }
  }'
```

### Input/Output Schema Mapping

Event Grid can transform between schemas:
- **Input schema**: What publishers send (set when creating the topic)
- **Output schema**: What subscribers receive (set per subscription, can differ from input)

| Input Schema | Output Schema Options |
|-------------|---------------------|
| EventGridEvent | EventGridEvent, CloudEvents, Custom |
| CloudEvents | EventGridEvent, CloudEvents, Custom |
| Custom | EventGridEvent, CloudEvents, Custom |

**Exam tip:** A single topic can serve subscribers expecting different schemas. The input schema is fixed at topic creation; output schema is configured per subscription.

### Event Domains for Multi-Tenant Scenarios

Event domains group up to **100,000 topics** under a single management endpoint:

```bash
# Create an event domain
az eventgrid domain create --name my-domain --resource-group myRG --location eastus

# Publish to a specific topic within the domain
curl -X POST "https://my-domain.eastus-1.eventgrid.azure.net/api/events" \
  -H "aeg-sas-key: <key>" \
  -H "Content-Type: application/json" \
  -d '[{
    "id": "event-001",
    "topic": "tenant-A",
    "eventType": "Order.Created",
    "subject": "/orders/ORD-123",
    "data": { "orderId": "ORD-123" },
    "dataVersion": "1.0",
    "eventTime": "2026-01-15T10:00:00Z"
  }]'
```

**Key points:**
- Each tenant gets their own topic within the domain
- Subscribers create subscriptions on individual domain topics
- Single endpoint and access key for all topics
- Azure RBAC can be applied per domain topic for tenant isolation

### Delivery with Managed Identity

Event Grid can use a managed identity to authenticate when delivering events to destinations:

```bash
# Enable system-assigned identity on a custom topic
az eventgrid topic update --name my-topic --resource-group myRG \
  --identity systemassigned

# Create subscription with identity-based delivery to Service Bus
az eventgrid event-subscription create \
  --name my-sub --source-resource-id "/subscriptions/.../topics/my-topic" \
  --endpoint-type servicebusqueue \
  --endpoint "/subscriptions/.../resourceGroups/.../providers/Microsoft.ServiceBus/namespaces/myNS/queues/myqueue" \
  --delivery-identity-endpoint-type servicebusqueue \
  --delivery-identity systemassigned
```

**Supported destinations for identity-based delivery:**
- Service Bus queues and topics
- Event Hubs
- Storage queues
- Azure Functions (via webhook with AAD)

**Exam tip:** Using managed identity for delivery eliminates the need to manage access keys in the subscription configuration. The identity must have the appropriate role on the destination resource (e.g., Azure Service Bus Data Sender).
```

### Step 3.2: Append CloudEvents commands to `05-backend-services/02-event-grid/cheat-sheet.md`

- [ ] Append the following section at the end of `05-backend-services/02-event-grid/cheat-sheet.md`:

```markdown

---

## CloudEvents & Event Domains --- Quick Reference

### CloudEvents Required Fields

| Field | Required | Description |
|-------|----------|-------------|
| `specversion` | Yes | Always `"1.0"` |
| `id` | Yes | Unique event ID |
| `source` | Yes | Origin URI |
| `type` | Yes | Event type (reverse-DNS convention) |

### Schema Mapping Cheat Sheet

| CloudEvents | EventGridEvent | Notes |
|------------|---------------|-------|
| `source` | `topic` | URI vs resource path |
| `type` | `eventType` | Reverse-DNS vs dot-separated |
| `time` | `eventTime` | Both RFC 3339 |
| `specversion` | `metadataVersion` | "1.0" vs "1" |
| `datacontenttype` | N/A | CloudEvents only |
| `dataschema` | `dataVersion` | URI vs string |

### CLI Commands for CloudEvents

```bash
# Create topic with CloudEvents input schema
az eventgrid topic create --name mytopic --resource-group myRG \
  --location eastus --input-schema cloudeventschemav1_0

# Create event domain
az eventgrid domain create --name mydomain --resource-group myRG --location eastus

# Enable managed identity on topic
az eventgrid topic update --name mytopic --resource-group myRG \
  --identity systemassigned
```

### Event Domain Limits

| Limit | Value |
|-------|-------|
| Topics per domain | 100,000 |
| Subscriptions per domain topic | 500 |
| Domain-scope subscriptions | 50 |

### CloudEvents Gotchas

1. **Input schema is set at topic creation** and cannot be changed.
2. **Output schema is set per subscription** and can differ from input schema.
3. **CloudEvents HTTP header**: `Content-Type: application/cloudevents+json` for structured mode.
4. **Event domains**: all topics share one endpoint and access key set.
5. **Managed identity delivery** requires the identity to have the correct role on the destination.
```

### Step 3.3: Append CloudEvents questions to `05-backend-services/02-event-grid/practice-questions.md`

- [ ] Append the following questions at the end of `05-backend-services/02-event-grid/practice-questions.md`:

```markdown

---

## Question (CE-1) --- CloudEvents Required Fields

You are publishing events to an Event Grid custom topic configured with CloudEvents v1.0 input schema. Which attribute is required in every CloudEvents message?

- A) datacontenttype
- B) subject
- C) source
- D) time

<details>
<summary>Answer</summary>

**C) source**

The four required CloudEvents attributes are: `specversion`, `id`, `source`, and `type`. All other attributes (`datacontenttype`, `subject`, `time`, `dataschema`) are optional. The `source` attribute identifies the context in which the event happened.

</details>

---

## Question (CE-2) --- Schema Mapping

A publisher sends events in CloudEvents format. A subscriber needs events in EventGridEvent format. How should you configure this?

- A) Configure the custom topic to output EventGridEvent schema
- B) Configure the event subscription to use EventGridEvent output schema
- C) Create a separate topic with EventGridEvent input schema
- D) Schema mapping is not supported between CloudEvents and EventGridEvent

<details>
<summary>Answer</summary>

**B) Configure the event subscription to use EventGridEvent output schema**

Output schema is configured per subscription, not per topic. Event Grid automatically maps between CloudEvents and EventGridEvent schemas. This allows a single topic to serve subscribers expecting different formats. The input schema is set at topic creation; the output schema is set per subscription.

</details>

---

## Question (CE-3) --- Event Domains

You need to route events for 50,000 tenants, each with independent subscribers. What is the most efficient Event Grid construct?

- A) Create 50,000 custom topics
- B) Use a single event domain with up to 100,000 domain topics
- C) Use a single custom topic with 50,000 event subscriptions
- D) Use Event Hubs partitions for tenant isolation

<details>
<summary>Answer</summary>

**B) Use a single event domain with up to 100,000 domain topics**

Event domains are designed for multi-tenant scenarios. A single domain can contain up to 100,000 topics, each with their own subscriptions. This provides a single management endpoint while maintaining per-tenant isolation. Creating 50,000 individual custom topics would be a management burden. A single topic with 50,000 subscriptions would not provide per-tenant filtering.

</details>
```

### Step 3.4: Commit Event Grid CloudEvents update

- [ ] Stage and commit all modified files in `05-backend-services/02-event-grid/`:
  ```
  git add 05-backend-services/02-event-grid/
  git commit -m "Add CloudEvents v1.0 depth and event domains to Event Grid content (AI-200 chunk 4)"
  ```

---

## Task 4: Azure Functions Managed Identity Update

### Context
Add managed identity and identity-based connection sections to the existing Azure Functions content in `05-backend-services/03-azure-functions/`. The existing files cover triggers, bindings, and hosting plans. We are adding identity-based connections (removing connection strings), Key Vault references, and managed identity trigger examples.

### Step 4.1: Append managed identity sections to `05-backend-services/03-azure-functions/notes.md`

- [ ] Append the following section at the end of `05-backend-services/03-azure-functions/notes.md`:

```markdown

---

## Identity-Based Connections (AI-200 Addition)

### Overview

Azure Functions supports identity-based connections as an alternative to connection strings for triggers and bindings. This eliminates the need to store secrets in application settings and aligns with zero-trust security principles.

### How Identity-Based Connections Work

Instead of a connection string like:
```
ServiceBusConnection = "Endpoint=sb://mynamespace.servicebus.windows.net/;SharedAccessKeyName=...;SharedAccessKey=..."
```

You configure a set of properties:
```
ServiceBusConnection__fullyQualifiedNamespace = "mynamespace.servicebus.windows.net"
```

The `__fullyQualifiedNamespace` suffix tells the Functions runtime to use the function app's managed identity to authenticate instead of a connection string.

### Supported Services for Identity-Based Connections

| Service | Connection Property | Required Role |
|---------|-------------------|---------------|
| Azure Service Bus | `__fullyQualifiedNamespace` | Azure Service Bus Data Receiver / Data Sender |
| Azure Event Hubs | `__fullyQualifiedNamespace` | Azure Event Hubs Data Receiver / Data Sender |
| Azure Storage (Blobs) | `__serviceUri` | Storage Blob Data Contributor |
| Azure Storage (Queues) | `__queueServiceUri` | Storage Queue Data Contributor |
| Azure Cosmos DB | `__accountEndpoint` | Cosmos DB Built-in Data Contributor |
| Azure SQL | Connection string with `Authentication=Active Directory Managed Identity` | db_datareader / db_datawriter |

### Configuring Identity-Based Connections

#### Step 1: Enable Managed Identity

```bash
# Enable system-assigned managed identity
az functionapp identity assign --name myfunc --resource-group myRG

# Or use a user-assigned managed identity
az functionapp identity assign --name myfunc --resource-group myRG \
  --identities /subscriptions/.../resourceGroups/.../providers/Microsoft.ManagedIdentity/userAssignedIdentities/myIdentity
```

#### Step 2: Assign RBAC Roles

```bash
# Get the principal ID
PRINCIPAL_ID=$(az functionapp identity show --name myfunc --resource-group myRG --query principalId -o tsv)

# Assign Service Bus Data Receiver role
az role assignment create --assignee $PRINCIPAL_ID \
  --role "Azure Service Bus Data Receiver" \
  --scope "/subscriptions/.../resourceGroups/.../providers/Microsoft.ServiceBus/namespaces/myNS"

# Assign Storage Blob Data Contributor role
az role assignment create --assignee $PRINCIPAL_ID \
  --role "Storage Blob Data Contributor" \
  --scope "/subscriptions/.../resourceGroups/.../providers/Microsoft.Storage/storageAccounts/myStorage"
```

#### Step 3: Configure App Settings (Identity-Based)

```bash
# Service Bus trigger --- identity-based
az functionapp config appsettings set --name myfunc --resource-group myRG \
  --settings "ServiceBusConnection__fullyQualifiedNamespace=mynamespace.servicebus.windows.net"

# Blob trigger --- identity-based
az functionapp config appsettings set --name myfunc --resource-group myRG \
  --settings "StorageConnection__serviceUri=https://mystorage.blob.core.windows.net"

# Cosmos DB trigger --- identity-based
az functionapp config appsettings set --name myfunc --resource-group myRG \
  --settings "CosmosConnection__accountEndpoint=https://mycosmos.documents.azure.com:443/"
```

### Identity-Based Trigger Examples

#### Service Bus Trigger with Managed Identity

```csharp
// No connection string needed --- uses __fullyQualifiedNamespace setting
[Function("ProcessOrder")]
public async Task Run(
    [ServiceBusTrigger("orders", Connection = "ServiceBusConnection")] ServiceBusReceivedMessage message,
    FunctionContext context)
{
    var logger = context.GetLogger("ProcessOrder");
    logger.LogInformation($"Processing order: {message.Body}");
    // The runtime authenticates using the function app's managed identity
}
```

App settings:
```
ServiceBusConnection__fullyQualifiedNamespace = mynamespace.servicebus.windows.net
```

#### Blob Trigger with Managed Identity

```csharp
[Function("ProcessBlob")]
public async Task Run(
    [BlobTrigger("uploads/{name}", Connection = "StorageConnection")] BlobClient blobClient,
    string name,
    FunctionContext context)
{
    var logger = context.GetLogger("ProcessBlob");
    var content = await blobClient.DownloadContentAsync();
    logger.LogInformation($"Processing blob: {name}, size: {content.Value.Content.ToMemory().Length}");
}
```

App settings:
```
StorageConnection__serviceUri = https://mystorage.blob.core.windows.net
```

### Key Vault References in Function App Settings

Instead of storing secrets directly in app settings, reference Azure Key Vault secrets:

```
@Microsoft.KeyVault(SecretUri=https://myvault.vault.azure.net/secrets/MySecret/)
@Microsoft.KeyVault(VaultName=myvault;SecretName=MySecret)
@Microsoft.KeyVault(VaultName=myvault;SecretName=MySecret;SecretVersion=abc123)
```

#### Configuration

```bash
# Grant Key Vault access to the function app's managed identity
az keyvault set-policy --name myvault --resource-group myRG \
  --object-id $PRINCIPAL_ID --secret-permissions get

# Or use RBAC (recommended):
az role assignment create --assignee $PRINCIPAL_ID \
  --role "Key Vault Secrets User" \
  --scope "/subscriptions/.../resourceGroups/.../providers/Microsoft.KeyVault/vaults/myvault"

# Set app setting with Key Vault reference
az functionapp config appsettings set --name myfunc --resource-group myRG \
  --settings "MyApiKey=@Microsoft.KeyVault(VaultName=myvault;SecretName=ApiKey)"
```

**Key points:**
- The function app needs a managed identity with access to the Key Vault
- Key Vault references are resolved at app startup and cached
- When the secret rotates in Key Vault, the app setting updates automatically (with some delay)
- Works with both system-assigned and user-assigned managed identities
- Supported on all hosting plans (Consumption, Premium, Dedicated, Flex Consumption)

### AzureWebJobsStorage with Managed Identity

The `AzureWebJobsStorage` setting (required for triggers/bindings) can also use identity-based connections:

```bash
# Replace connection string with identity-based settings
az functionapp config appsettings set --name myfunc --resource-group myRG \
  --settings "AzureWebJobsStorage__accountName=mystorageaccount"
```

This eliminates the storage account connection string from app settings entirely. The function app's managed identity needs **Storage Blob Data Owner** and **Storage Queue Data Contributor** roles on the storage account.

### Exam Tips for Identity-Based Connections

1. **The `__` (double underscore) suffix** is the key indicator of identity-based connections.
2. **System-assigned identity is simplest** but tied to the resource lifecycle.
3. **User-assigned identity** is portable across resources and survives resource deletion/recreation.
4. **Key Vault references** use the `@Microsoft.KeyVault(...)` syntax in app settings.
5. **Identity-based connections require RBAC role assignments** on the target resource.
6. **AzureWebJobsStorage** can use `__accountName` suffix for identity-based storage access.
```

### Step 4.2: Append identity commands to `05-backend-services/03-azure-functions/cheat-sheet.md`

- [ ] Append the following section at the end of `05-backend-services/03-azure-functions/cheat-sheet.md`:

```markdown

---

## Managed Identity & Key Vault --- Quick Reference

### Enable Managed Identity

```bash
# System-assigned
az functionapp identity assign --name myfunc --resource-group myRG

# User-assigned
az functionapp identity assign --name myfunc --resource-group myRG \
  --identities <identity-resource-id>

# Show identity
az functionapp identity show --name myfunc --resource-group myRG
```

### Identity-Based Connection Settings

| Service | Setting Suffix | Example |
|---------|---------------|---------|
| Service Bus | `__fullyQualifiedNamespace` | `mynamespace.servicebus.windows.net` |
| Event Hubs | `__fullyQualifiedNamespace` | `mynamespace.servicebus.windows.net` |
| Storage (Blobs) | `__serviceUri` | `https://mystorage.blob.core.windows.net` |
| Storage (Queues) | `__queueServiceUri` | `https://mystorage.queue.core.windows.net` |
| Cosmos DB | `__accountEndpoint` | `https://mycosmos.documents.azure.com:443/` |
| AzureWebJobsStorage | `__accountName` | `mystorageaccount` |

### Required RBAC Roles

| Service | Operation | Role |
|---------|-----------|------|
| Service Bus | Trigger (receive) | Azure Service Bus Data Receiver |
| Service Bus | Output (send) | Azure Service Bus Data Sender |
| Event Hubs | Trigger (receive) | Azure Event Hubs Data Receiver |
| Event Hubs | Output (send) | Azure Event Hubs Data Sender |
| Blob Storage | Trigger/Input/Output | Storage Blob Data Contributor |
| Queue Storage | Trigger/Output | Storage Queue Data Contributor |
| Cosmos DB | Trigger/Input/Output | Cosmos DB Built-in Data Contributor |
| Key Vault | Read secrets | Key Vault Secrets User |
| Storage (WebJobs) | Runtime storage | Storage Blob Data Owner + Storage Queue Data Contributor |

### Key Vault Reference Syntax

```
# Full URI (with optional version)
@Microsoft.KeyVault(SecretUri=https://myvault.vault.azure.net/secrets/MySecret/)

# Short form
@Microsoft.KeyVault(VaultName=myvault;SecretName=MySecret)

# With specific version
@Microsoft.KeyVault(VaultName=myvault;SecretName=MySecret;SecretVersion=abc123)
```

### Identity Gotchas

1. **Double underscore (`__`)** in setting names indicates identity-based connection.
2. **Key Vault references** need the managed identity to have Key Vault access (policy or RBAC).
3. **AzureWebJobsStorage** requires **Storage Blob Data Owner** (not just Contributor) for identity-based access.
4. **Role assignment propagation** can take up to 5 minutes after creation.
5. **User-assigned identity** must be specified in the connection setting if multiple identities are assigned.
```

### Step 4.3: Append identity questions to `05-backend-services/03-azure-functions/practice-questions.md`

- [ ] Append the following questions at the end of `05-backend-services/03-azure-functions/practice-questions.md`:

```markdown

---

## Question (MI-1) --- Identity-Based Service Bus Connection

You want to configure an Azure Function with a Service Bus trigger that uses managed identity instead of a connection string. Which app setting should you configure?

- A) `ServiceBusConnection = "Endpoint=sb://mynamespace.servicebus.windows.net/"`
- B) `ServiceBusConnection__fullyQualifiedNamespace = "mynamespace.servicebus.windows.net"`
- C) `ServiceBusConnection__connectionString = "mynamespace.servicebus.windows.net"`
- D) `ServiceBusConnection__managedIdentity = "true"`

<details>
<summary>Answer</summary>

**B) `ServiceBusConnection__fullyQualifiedNamespace = "mynamespace.servicebus.windows.net"`**

Identity-based connections use the `__fullyQualifiedNamespace` suffix (double underscore) to indicate that the Functions runtime should authenticate using managed identity instead of a connection string. Option A is a partial connection string, not identity-based. Options C and D use incorrect suffixes.

</details>

---

## Question (MI-2) --- Key Vault Reference Syntax

You need to store an API key in Azure Key Vault and reference it from an Azure Function app setting. Which syntax is correct?

- A) `MyApiKey = "keyvault://myvault/secrets/ApiKey"`
- B) `MyApiKey = "@Microsoft.KeyVault(VaultName=myvault;SecretName=ApiKey)"`
- C) `MyApiKey = "${keyvault:myvault:ApiKey}"`
- D) `MyApiKey = "Microsoft.KeyVault.Secret(myvault, ApiKey)"`

<details>
<summary>Answer</summary>

**B) `MyApiKey = "@Microsoft.KeyVault(VaultName=myvault;SecretName=ApiKey)"`**

Key Vault references in Azure Function app settings use the `@Microsoft.KeyVault(...)` syntax. The function app's managed identity must have access to the Key Vault (via access policy or RBAC with Key Vault Secrets User role). The other formats are not valid Key Vault reference syntaxes.

</details>

---

## Question (MI-3) --- AzureWebJobsStorage Identity

You are removing all connection strings from your Azure Function app. What role does the function app's managed identity need on the storage account used for AzureWebJobsStorage?

- A) Storage Blob Data Contributor
- B) Storage Blob Data Owner and Storage Queue Data Contributor
- C) Storage Account Contributor
- D) Reader and Data Access

<details>
<summary>Answer</summary>

**B) Storage Blob Data Owner and Storage Queue Data Contributor**

The AzureWebJobsStorage identity-based connection requires **Storage Blob Data Owner** (not just Contributor, because the runtime needs to manage blob leases) and **Storage Queue Data Contributor** (for internal queue operations). Storage Account Contributor is a management-plane role and does not grant data-plane access. Reader and Data Access is insufficient.

</details>
```

### Step 4.4: Commit Azure Functions managed identity update

- [ ] Stage and commit all modified files in `05-backend-services/03-azure-functions/`:
  ```
  git add 05-backend-services/03-azure-functions/
  git commit -m "Add managed identity and Key Vault reference patterns to Azure Functions (AI-200 chunk 4)"
  ```

---

## Task 5: OpenTelemetry --- Full 5-File Creation (NEW)

### Context
Create complete new content for `07-observability/01-opentelemetry/`. This is the only entirely new topic in Chunk 4. Covers Azure Monitor OpenTelemetry Distro for .NET, custom spans/traces, metrics, exporters, correlation, distributed tracing, and sampling.

### Step 5.1: Write `07-observability/01-opentelemetry/README.md`

- [ ] Write `07-observability/01-opentelemetry/README.md` with the following content:

```markdown
# OpenTelemetry for Azure Monitor

## Overview

OpenTelemetry (OTel) is a vendor-neutral observability framework that provides standardized APIs, SDKs, and tools for generating telemetry data (traces, metrics, logs). Azure Monitor provides an OpenTelemetry distribution for .NET that simplifies sending telemetry to Application Insights while maintaining portability across observability backends.

This topic covers the Azure Monitor OpenTelemetry Distro for .NET, custom instrumentation, distributed tracing patterns, and sampling configuration --- all critical for AI-200 exam readiness.

## Learning Objectives

After completing this topic, you will be able to:

- Configure the Azure Monitor OpenTelemetry Distro in ASP.NET Core applications
- Create custom spans and traces for business-critical operations
- Implement custom metrics (counters, histograms, gauges) for application monitoring
- Configure sampling strategies to control telemetry volume and cost
- Understand distributed tracing correlation (trace ID, span ID, W3C TraceContext)
- Use exporters to route telemetry to Azure Monitor and other backends
- Diagnose distributed applications using trace correlation in Application Insights

## Exam Relevance (AI-200)

- **Medium-high weight** --- OpenTelemetry is the recommended instrumentation approach for new .NET applications
- Expect questions on distro setup, custom spans, sampling configuration, and the relationship between OTel concepts and Application Insights tables
- Code-based questions may test `ActivitySource`, `Meter`, and `UseAzureMonitor()` configuration

## Prerequisites

- .NET 8 SDK installed
- Azure subscription with Application Insights resource (workspace-based)
- Familiarity with ASP.NET Core middleware pipeline

## Files in This Topic

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes on OpenTelemetry with Azure Monitor |
| [cheat-sheet.md](cheat-sheet.md) | NuGet packages, configuration patterns, key APIs |
| [practice-questions.md](practice-questions.md) | 10 multiple-choice questions with detailed explanations |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step lab for instrumenting an ASP.NET Core app |
| [code-examples/](code-examples/) | C# examples for custom traces, metrics, and exporters |
```

### Step 5.2: Write `07-observability/01-opentelemetry/notes.md`

- [ ] Write `07-observability/01-opentelemetry/notes.md` with the following content:

```markdown
# OpenTelemetry for Azure Monitor --- Study Notes

## 1. OpenTelemetry Fundamentals

### What is OpenTelemetry?

OpenTelemetry (OTel) is a CNCF (Cloud Native Computing Foundation) project that provides a unified set of APIs, SDKs, and tools for generating, collecting, and exporting telemetry data. It is the industry-standard observability framework, replacing vendor-specific SDKs.

### Three Pillars of Observability

| Pillar | OTel Concept | Application Insights Table | Description |
|--------|-------------|--------------------------|-------------|
| **Traces** | Spans / Activities | `requests`, `dependencies` | Distributed tracing across services |
| **Metrics** | Instruments / Meters | `customMetrics`, `performanceCounters` | Numerical measurements over time |
| **Logs** | Log Records | `traces`, `exceptions` | Structured log messages |

### Key Terminology

| OTel Term | .NET Equivalent | Description |
|-----------|----------------|-------------|
| Trace | Distributed trace | End-to-end path of a request across services |
| Span | Activity | A single unit of work within a trace |
| TraceId | Activity.TraceId | Unique identifier shared across all spans in a trace |
| SpanId | Activity.SpanId | Unique identifier for a single span |
| Meter | Meter | Named grouping of instruments (metrics) |
| Instrument | Counter, Histogram, etc. | A specific metric measurement tool |
| Exporter | Exporter | Sends telemetry to a backend (Azure Monitor, Jaeger, etc.) |
| Resource | Resource | Metadata about the service (name, version, instance) |

---

## 2. Azure Monitor OpenTelemetry Distro

### What is the Distro?

The Azure Monitor OpenTelemetry Distro (`Azure.Monitor.OpenTelemetry.AspNetCore`) is a pre-configured distribution that bundles:
- The Azure Monitor exporter (sends data to Application Insights)
- Common .NET instrumentation libraries (ASP.NET Core, HttpClient, SQL Client)
- Recommended default configuration for Azure workloads

**This is the recommended approach for new .NET projects** --- it replaces the classic `Microsoft.ApplicationInsights.AspNetCore` SDK.

### Package

```
Azure.Monitor.OpenTelemetry.AspNetCore
```

### Minimal Setup

```csharp
using Azure.Monitor.OpenTelemetry.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// One-line setup: adds traces, metrics, and logs with Azure Monitor exporter
builder.Services.AddOpenTelemetry().UseAzureMonitor();

var app = builder.Build();
app.MapGet("/", () => "Hello, OpenTelemetry!");
app.Run();
```

The connection string is read from:
1. `APPLICATIONINSIGHTS_CONNECTION_STRING` environment variable (preferred)
2. `AzureMonitor:ConnectionString` in configuration (appsettings.json)
3. Passed directly in code via `UseAzureMonitor(o => o.ConnectionString = "...")`

### What the Distro Auto-Instruments

| Signal | What is Collected | Library |
|--------|------------------|---------|
| Traces | Incoming HTTP requests | ASP.NET Core instrumentation |
| Traces | Outgoing HTTP calls | HttpClient instrumentation |
| Traces | SQL queries | SqlClient instrumentation |
| Metrics | HTTP request duration, count | ASP.NET Core metrics |
| Metrics | Runtime metrics (GC, thread pool) | Runtime instrumentation |
| Logs | ILogger output | OpenTelemetry logging provider |

---

## 3. Distributed Tracing

### Concepts

Distributed tracing tracks a request as it flows through multiple services. Each service creates one or more **spans** (called **Activities** in .NET) that are linked by a shared **trace ID**.

```
Client Request
  |
  +-- [Span: API Gateway] traceId=abc, spanId=001
       |
       +-- [Span: Order Service] traceId=abc, spanId=002, parentId=001
       |    |
       |    +-- [Span: SQL Query] traceId=abc, spanId=003, parentId=002
       |
       +-- [Span: Payment Service] traceId=abc, spanId=004, parentId=001
```

### W3C TraceContext

OpenTelemetry uses the W3C TraceContext standard for propagating trace context across service boundaries via HTTP headers:

- **`traceparent`**: `{version}-{traceId}-{parentSpanId}-{traceFlags}`
  - Example: `00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01`
- **`tracestate`**: Vendor-specific trace data (key-value pairs)

Application Insights maps these to:
- `operation_Id` = trace ID (shared across all spans in one distributed operation)
- `operation_ParentId` = parent span ID
- `id` = current span ID

### Custom Spans with ActivitySource

Create custom spans to track business-critical operations:

```csharp
using System.Diagnostics;

// Define an ActivitySource for your service (typically one per service)
private static readonly ActivitySource ActivitySource = new("MyApp.OrderService");

public async Task<Order> ProcessOrderAsync(OrderRequest request)
{
    // Start a new span (child of the current span)
    using var activity = ActivitySource.StartActivity("ProcessOrder");

    // Add attributes (tags) to the span
    activity?.SetTag("order.id", request.OrderId);
    activity?.SetTag("order.amount", request.Amount);
    activity?.SetTag("order.customer", request.CustomerId);

    // Add an event (annotation) within the span
    activity?.AddEvent(new ActivityEvent("OrderValidated"));

    var result = await SaveOrderAsync(request);

    activity?.SetTag("order.status", result.Status);

    if (result.Status == "Failed")
    {
        activity?.SetStatus(ActivityStatusCode.Error, "Order processing failed");
    }

    return result;
}
```

**Register the ActivitySource with OpenTelemetry:**

```csharp
builder.Services.AddOpenTelemetry()
    .UseAzureMonitor()
    .WithTracing(tracing =>
    {
        tracing.AddSource("MyApp.OrderService");  // Register your ActivitySource
    });
```

### Span Attributes Best Practices

- Use **semantic conventions** from OpenTelemetry (e.g., `http.request.method`, `db.system`)
- Add business-relevant attributes (e.g., `order.id`, `tenant.id`)
- Do not add high-cardinality values as attributes (e.g., full request bodies)
- Use events (`AddEvent`) for point-in-time occurrences within a span

---

## 4. Custom Metrics

### Meter and Instruments

OpenTelemetry defines several instrument types:

| Instrument | .NET Type | Use Case | Example |
|-----------|-----------|----------|---------|
| **Counter** | `Counter<T>` | Monotonically increasing value | Request count, orders processed |
| **UpDownCounter** | `UpDownCounter<T>` | Value that can increase or decrease | Active connections, queue depth |
| **Histogram** | `Histogram<T>` | Distribution of values | Request duration, payload size |
| **ObservableGauge** | `ObservableGauge<T>` | Sampled value (callback-based) | CPU usage, memory usage |
| **ObservableCounter** | `ObservableCounter<T>` | Monotonic value (callback-based) | Total bytes read |

### Creating Custom Metrics

```csharp
using System.Diagnostics.Metrics;

// Define a Meter for your service (one per logical component)
private static readonly Meter AppMeter = new("MyApp.Metrics");

// Define instruments
private static readonly Counter<long> OrdersProcessed =
    AppMeter.CreateCounter<long>("myapp.orders.processed", "orders", "Number of orders processed");

private static readonly Histogram<double> OrderProcessingDuration =
    AppMeter.CreateHistogram<double>("myapp.orders.duration", "ms", "Order processing duration");

private static readonly UpDownCounter<int> ActiveSessions =
    AppMeter.CreateUpDownCounter<int>("myapp.sessions.active", "sessions", "Active user sessions");

// Use instruments
public async Task ProcessOrder(Order order)
{
    var stopwatch = Stopwatch.StartNew();

    await DoWorkAsync(order);

    stopwatch.Stop();

    // Record metric values with optional tags
    OrdersProcessed.Add(1,
        new KeyValuePair<string, object?>("order.type", order.Type),
        new KeyValuePair<string, object?>("order.region", order.Region));

    OrderProcessingDuration.Record(stopwatch.Elapsed.TotalMilliseconds,
        new KeyValuePair<string, object?>("order.type", order.Type));
}
```

**Register the Meter with OpenTelemetry:**

```csharp
builder.Services.AddOpenTelemetry()
    .UseAzureMonitor()
    .WithMetrics(metrics =>
    {
        metrics.AddMeter("MyApp.Metrics");  // Register your Meter
    });
```

### Metrics in Application Insights

Custom metrics appear in the `customMetrics` table in Log Analytics:

```kql
customMetrics
| where name == "myapp.orders.processed"
| summarize total = sum(value) by bin(timestamp, 1h)
| render timechart
```

---

## 5. Logging with OpenTelemetry

### ILogger Integration

The OpenTelemetry distro automatically captures `ILogger` output and sends it to Application Insights as trace telemetry.

```csharp
public class OrderController : ControllerBase
{
    private readonly ILogger<OrderController> _logger;

    public OrderController(ILogger<OrderController> logger) => _logger = logger;

    [HttpPost]
    public IActionResult CreateOrder(OrderRequest request)
    {
        _logger.LogInformation("Creating order {OrderId} for customer {CustomerId}",
            request.OrderId, request.CustomerId);

        // Structured log parameters become custom dimensions in Application Insights
        // Accessible in KQL as customDimensions.OrderId, customDimensions.CustomerId

        return Ok();
    }
}
```

### Log Levels and Filtering

Configure log levels in `appsettings.json`:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "MyApp": "Debug"
    }
  }
}
```

**Exam tip:** Log messages appear in the `traces` table in Application Insights (not `logs`). Exceptions appear in the `exceptions` table.

---

## 6. Exporters

### What is an Exporter?

An exporter sends collected telemetry data to a backend system. The Azure Monitor exporter sends data to Application Insights.

### Available Exporters for .NET

| Exporter | Package | Backend |
|----------|---------|---------|
| Azure Monitor | `Azure.Monitor.OpenTelemetry.Exporter` | Application Insights |
| Console | `OpenTelemetry.Exporter.Console` | Standard output (dev only) |
| OTLP | `OpenTelemetry.Exporter.OpenTelemetryProtocol` | Any OTLP-compatible backend |
| Zipkin | `OpenTelemetry.Exporter.Zipkin` | Zipkin |
| Prometheus | `OpenTelemetry.Exporter.Prometheus.AspNetCore` | Prometheus scrape endpoint |

### Multi-Exporter Configuration

Send telemetry to both Azure Monitor and console (for development):

```csharp
builder.Services.AddOpenTelemetry()
    .UseAzureMonitor()
    .WithTracing(tracing =>
    {
        tracing.AddSource("MyApp.OrderService");
        tracing.AddConsoleExporter();  // Also write to console for debugging
    })
    .WithMetrics(metrics =>
    {
        metrics.AddMeter("MyApp.Metrics");
        metrics.AddConsoleExporter();
    });
```

### OTLP Exporter

Send to any OpenTelemetry Protocol-compatible backend:

```csharp
builder.Services.AddOpenTelemetry()
    .UseAzureMonitor()
    .WithTracing(tracing =>
    {
        tracing.AddOtlpExporter(o =>
        {
            o.Endpoint = new Uri("http://localhost:4317");
            o.Protocol = OpenTelemetry.Exporter.OtlpExportProtocol.Grpc;
        });
    });
```

---

## 7. Sampling

### Why Sample?

Sampling reduces the volume of telemetry sent to the backend, controlling costs without losing statistical accuracy. OpenTelemetry supports several sampling strategies.

### Sampling Types

| Sampler | Behavior | Use Case |
|---------|----------|----------|
| **AlwaysOn** | Record all traces | Development, low-traffic apps |
| **AlwaysOff** | Record no traces | Disabled tracing |
| **TraceIdRatio** | Sample based on trace ID hash (e.g., 50%) | Production with predictable volume |
| **ParentBased** | Inherit sampling decision from parent span | Distributed systems (default) |

### Configuring Sampling

```csharp
builder.Services.AddOpenTelemetry()
    .UseAzureMonitor()
    .WithTracing(tracing =>
    {
        // Sample 25% of traces (based on trace ID hash for consistency)
        tracing.SetSampler(new TraceIdRatioBasedSampler(0.25));
    });
```

### Azure Monitor Sampling

The Azure Monitor distro applies its own sampling on top of OpenTelemetry sampling:

```csharp
builder.Services.AddOpenTelemetry()
    .UseAzureMonitor(options =>
    {
        // Configure Azure Monitor-specific sampling ratio (0.0 to 1.0)
        options.SamplingRatio = 0.5f;  // Keep 50% of telemetry
    });
```

### Sampling Considerations

- **TraceIdRatio is deterministic**: The same trace ID always gets the same sampling decision, so all spans in a trace are either all sampled or all dropped.
- **ParentBased** (default): If the parent span was sampled, children are also sampled. This preserves complete traces.
- **Azure Monitor ingestion sampling** is applied server-side --- it does not reduce network traffic.
- **Head sampling** (at span creation) is more efficient than **tail sampling** (after span completion).

### Comparison: OTel Sampling vs Application Insights Sampling

| Feature | OTel TraceIdRatio | App Insights Adaptive | App Insights Fixed-Rate | App Insights Ingestion |
|---------|-------------------|----------------------|------------------------|----------------------|
| Where applied | SDK (head) | SDK (automatic) | SDK (manual) | Server-side |
| Deterministic | Yes (trace ID) | No (adaptive) | Yes (percentage) | Yes (percentage) |
| Reduces network | Yes | Yes | Yes | No |
| Preserves traces | Yes | Partial | Yes | Yes |
| Default in distro | ParentBased | N/A (classic SDK) | N/A | N/A |

---

## 8. Resource Configuration

### Setting Service Name and Version

The **resource** identifies the service emitting telemetry. It maps to the **cloud role name** in Application Insights (used by Application Map).

```csharp
builder.Services.AddOpenTelemetry()
    .UseAzureMonitor()
    .ConfigureResource(resource =>
    {
        resource.AddService(
            serviceName: "OrderService",
            serviceVersion: "1.0.0",
            serviceInstanceId: Environment.MachineName);
    });
```

**Exam tip:** `serviceName` maps to `cloud_RoleName` in Application Insights. Each microservice should have a unique service name so they appear as separate nodes in Application Map.

### Environment Variables

| Variable | Description |
|----------|-------------|
| `OTEL_SERVICE_NAME` | Service name (alternative to code-based config) |
| `OTEL_RESOURCE_ATTRIBUTES` | Key-value resource attributes (e.g., `service.version=1.0.0`) |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | Application Insights connection string |

---

## 9. OpenTelemetry in Azure Functions

### Isolated Worker Model Setup

```csharp
var host = new HostBuilder()
    .ConfigureFunctionsWebApplication()
    .ConfigureServices(services =>
    {
        services.AddOpenTelemetry()
            .UseAzureMonitor()
            .WithTracing(tracing =>
            {
                tracing.AddSource("MyFunctionApp");
            })
            .WithMetrics(metrics =>
            {
                metrics.AddMeter("MyFunctionApp.Metrics");
            });
    })
    .Build();

host.Run();
```

### Key Considerations for Functions

- Use the isolated worker model (in-process model does not fully support OTel)
- The `APPLICATIONINSIGHTS_CONNECTION_STRING` app setting is automatically used
- Custom spans and metrics work the same as in ASP.NET Core
- Function invocations appear as request telemetry with the function name

---

## 10. Migration from Classic SDK

### Classic SDK vs OpenTelemetry Distro

| Feature | Classic SDK | OpenTelemetry Distro |
|---------|------------|---------------------|
| Package | `Microsoft.ApplicationInsights.AspNetCore` | `Azure.Monitor.OpenTelemetry.AspNetCore` |
| Vendor lock-in | Yes (App Insights only) | No (vendor-neutral) |
| Custom telemetry | `TelemetryClient.TrackEvent()` | `ActivitySource` / `Meter` |
| Telemetry processors | `ITelemetryProcessor` | OTel Processor pipeline |
| Telemetry initializers | `ITelemetryInitializer` | Resource attributes / enrichment |
| Sampling | Adaptive / Fixed-Rate | TraceIdRatio / ParentBased |
| Status | Supported but not recommended for new projects | **Recommended for new projects** |

### Migration Steps

1. Replace `Microsoft.ApplicationInsights.AspNetCore` with `Azure.Monitor.OpenTelemetry.AspNetCore`
2. Replace `builder.Services.AddApplicationInsightsTelemetry()` with `builder.Services.AddOpenTelemetry().UseAzureMonitor()`
3. Replace `TelemetryClient.TrackEvent()` with `ActivitySource.StartActivity()` and `Meter.CreateCounter()`
4. Replace `ITelemetryInitializer` with resource attributes or enrichment
5. Replace `ITelemetryProcessor` with OpenTelemetry processor pipeline

**Exam tip:** Know that `Azure.Monitor.OpenTelemetry.AspNetCore` is the recommended package for new projects and replaces `Microsoft.ApplicationInsights.AspNetCore`.
```

### Step 5.3: Write `07-observability/01-opentelemetry/cheat-sheet.md`

- [ ] Write `07-observability/01-opentelemetry/cheat-sheet.md` with the following content:

```markdown
# Cheat Sheet --- OpenTelemetry for Azure Monitor

## NuGet Packages

| Package | Purpose |
|---------|---------|
| `Azure.Monitor.OpenTelemetry.AspNetCore` | Full distro (recommended for ASP.NET Core) |
| `Azure.Monitor.OpenTelemetry.Exporter` | Exporter only (when you configure OTel manually) |
| `OpenTelemetry.Exporter.Console` | Console output (development) |
| `OpenTelemetry.Exporter.OpenTelemetryProtocol` | OTLP exporter |
| `OpenTelemetry.Instrumentation.Http` | HttpClient auto-instrumentation |
| `OpenTelemetry.Instrumentation.SqlClient` | SQL auto-instrumentation |
| `OpenTelemetry.Instrumentation.AspNetCore` | ASP.NET Core auto-instrumentation |

## Minimal Setup

```csharp
// Program.cs --- one-line setup
builder.Services.AddOpenTelemetry().UseAzureMonitor();
```

## Connection String Configuration (Priority Order)

1. `APPLICATIONINSIGHTS_CONNECTION_STRING` environment variable
2. `AzureMonitor:ConnectionString` in appsettings.json
3. Code: `UseAzureMonitor(o => o.ConnectionString = "...")`

## Custom Traces (ActivitySource)

```csharp
// Define (typically static field)
private static readonly ActivitySource Source = new("MyApp.Service");

// Use
using var activity = Source.StartActivity("OperationName");
activity?.SetTag("key", "value");
activity?.AddEvent(new ActivityEvent("EventName"));
activity?.SetStatus(ActivityStatusCode.Error, "description");

// Register
builder.Services.AddOpenTelemetry().UseAzureMonitor()
    .WithTracing(t => t.AddSource("MyApp.Service"));
```

## Custom Metrics (Meter)

```csharp
// Define
private static readonly Meter AppMeter = new("MyApp.Metrics");
private static readonly Counter<long> RequestCount = AppMeter.CreateCounter<long>("myapp.requests");
private static readonly Histogram<double> Duration = AppMeter.CreateHistogram<double>("myapp.duration", "ms");

// Use
RequestCount.Add(1, new KeyValuePair<string, object?>("route", "/api/orders"));
Duration.Record(elapsed.TotalMilliseconds);

// Register
builder.Services.AddOpenTelemetry().UseAzureMonitor()
    .WithMetrics(m => m.AddMeter("MyApp.Metrics"));
```

## Instrument Types

| Type | Direction | Example |
|------|-----------|---------|
| `Counter<T>` | Only up | Orders processed |
| `UpDownCounter<T>` | Up or down | Active connections |
| `Histogram<T>` | Distribution | Request duration |
| `ObservableGauge<T>` | Callback (snapshot) | CPU usage |
| `ObservableCounter<T>` | Callback (monotonic) | Total bytes |

## OTel to Application Insights Mapping

| OTel Concept | App Insights Table | Notes |
|-------------|-------------------|-------|
| Server span (incoming) | `requests` | HTTP requests to your app |
| Client span (outgoing) | `dependencies` | HTTP, SQL, external calls |
| Log record | `traces` | ILogger output |
| Exception | `exceptions` | Logged exceptions |
| Counter / Histogram | `customMetrics` | Custom instruments |
| Span event | Part of span in `requests`/`dependencies` | AddEvent() |

## W3C TraceContext Headers

| Header | Format | Example |
|--------|--------|---------|
| `traceparent` | `{version}-{traceId}-{spanId}-{flags}` | `00-abc123...-def456...-01` |
| `tracestate` | `key=value,key=value` | `az=abc123` |

## App Insights Correlation Fields

| Field | OTel Equivalent | Description |
|-------|----------------|-------------|
| `operation_Id` | TraceId | Shared across all spans in a trace |
| `operation_ParentId` | ParentSpanId | Parent span reference |
| `id` | SpanId | Current span identifier |
| `cloud_RoleName` | `service.name` resource | Service name in App Map |

## Sampling Configuration

```csharp
// TraceIdRatio sampling (25%)
.WithTracing(t => t.SetSampler(new TraceIdRatioBasedSampler(0.25)));

// Azure Monitor sampling ratio
.UseAzureMonitor(o => o.SamplingRatio = 0.5f);
```

## Resource Configuration

```csharp
.ConfigureResource(r => r.AddService("MyService", serviceVersion: "1.0.0"));
```

## Environment Variables

| Variable | Purpose |
|----------|---------|
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | App Insights connection |
| `OTEL_SERVICE_NAME` | Service name |
| `OTEL_RESOURCE_ATTRIBUTES` | Resource attributes |
| `OTEL_TRACES_SAMPLER` | Sampler type |
| `OTEL_TRACES_SAMPLER_ARG` | Sampler argument (e.g., ratio) |

## Common Exam Gotchas

1. **`Azure.Monitor.OpenTelemetry.AspNetCore`** is the recommended package, not `Microsoft.ApplicationInsights.AspNetCore`.
2. **ActivitySource** (not TelemetryClient) is how you create custom spans in OTel.
3. **Meter** (not TelemetryClient) is how you create custom metrics in OTel.
4. **`service.name`** maps to `cloud_RoleName` in Application Insights --- set it for Application Map.
5. **Logs go to the `traces` table** in Application Insights (not a `logs` table).
6. **TraceIdRatio sampling is deterministic** --- same trace ID always gets the same decision.
7. **ParentBased is the default sampler** --- children inherit the parent's sampling decision.
8. **Connection string** (not instrumentation key) is the correct way to connect to Application Insights.
9. **Custom spans require `AddSource()`** registration; custom metrics require `AddMeter()`.
10. **The distro auto-instruments** ASP.NET Core, HttpClient, and SqlClient without additional code.
```

### Step 5.4: Write `07-observability/01-opentelemetry/practice-questions.md`

- [ ] Write `07-observability/01-opentelemetry/practice-questions.md` with the following content:

```markdown
# Practice Questions --- OpenTelemetry for Azure Monitor

## Question 1 --- Recommended Package

You are creating a new ASP.NET Core web API and want to send telemetry to Application Insights. Which NuGet package should you use?

- A) Microsoft.ApplicationInsights.AspNetCore
- B) Azure.Monitor.OpenTelemetry.AspNetCore
- C) OpenTelemetry.Exporter.AzureMonitor
- D) Microsoft.Extensions.Logging.ApplicationInsights

<details>
<summary>Answer</summary>

**B) Azure.Monitor.OpenTelemetry.AspNetCore**

`Azure.Monitor.OpenTelemetry.AspNetCore` is the Azure Monitor OpenTelemetry Distro, which is the recommended package for new ASP.NET Core projects. It replaces the classic `Microsoft.ApplicationInsights.AspNetCore` SDK. It bundles the Azure Monitor exporter with common .NET instrumentation libraries. `OpenTelemetry.Exporter.AzureMonitor` is the exporter-only package (used for manual configuration).

</details>

---

## Question 2 --- Custom Span Creation

You need to create a custom span to track an order processing operation in your application. Which .NET type should you use?

- A) TelemetryClient
- B) ActivitySource
- C) ILogger
- D) Meter

<details>
<summary>Answer</summary>

**B) ActivitySource**

In OpenTelemetry for .NET, `ActivitySource` is used to create custom spans (Activities). You define an `ActivitySource` and call `StartActivity()` to create spans. `TelemetryClient` is from the classic Application Insights SDK. `ILogger` is for log messages. `Meter` is for custom metrics, not traces.

</details>

---

## Question 3 --- Metric Instrument Selection

You want to track the number of items currently in a processing queue. The value can increase and decrease. Which instrument type should you use?

- A) Counter<int>
- B) Histogram<int>
- C) UpDownCounter<int>
- D) ObservableGauge<int>

<details>
<summary>Answer</summary>

**C) UpDownCounter<int>**

`UpDownCounter` is designed for values that can increase and decrease, such as queue depth or active connections. `Counter` is monotonically increasing only (e.g., total requests). `Histogram` records distributions (e.g., request duration). `ObservableGauge` is callback-based for point-in-time measurements --- `UpDownCounter` is more appropriate for explicit increment/decrement operations.

</details>

---

## Question 4 --- Sampling Strategy

You want to sample 25% of traces in a distributed system with multiple services. You need to ensure that if a trace is sampled, all spans within that trace are also sampled. Which sampler should you use?

- A) AlwaysOn
- B) TraceIdRatioBasedSampler
- C) ParentBasedSampler wrapping TraceIdRatioBasedSampler
- D) Fixed-rate ingestion sampling

<details>
<summary>Answer</summary>

**C) ParentBasedSampler wrapping TraceIdRatioBasedSampler**

`ParentBasedSampler` inherits the sampling decision from the parent span, ensuring all spans in a trace are either all sampled or all dropped. When there is no parent (root span), it delegates to the inner sampler (`TraceIdRatioBasedSampler` at 25%). `TraceIdRatioBasedSampler` alone is deterministic per trace ID but does not propagate decisions across services. Ingestion sampling is server-side and does not reduce network traffic.

</details>

---

## Question 5 --- Application Map Identity

You have three microservices sending telemetry to Application Insights via OpenTelemetry. All three appear as a single node in Application Map. What should you configure?

- A) Set a unique `APPLICATIONINSIGHTS_CONNECTION_STRING` for each service
- B) Set a unique `service.name` resource attribute for each service
- C) Use a different `ActivitySource` name for each service
- D) Configure separate sampling ratios for each service

<details>
<summary>Answer</summary>

**B) Set a unique `service.name` resource attribute for each service**

The `service.name` resource attribute maps to `cloud_RoleName` in Application Insights, which Application Map uses to identify distinct nodes. Each microservice must set a unique service name using `ConfigureResource(r => r.AddService("UniqueServiceName"))`. Using different connection strings would send data to different Application Insights resources. ActivitySource names do not affect Application Map. Sampling ratios are unrelated.

</details>

---

## Question 6 --- OTel to App Insights Mapping

Where do OpenTelemetry log records (from ILogger) appear in Application Insights?

- A) The `logs` table
- B) The `traces` table
- C) The `requests` table
- D) The `customEvents` table

<details>
<summary>Answer</summary>

**B) The `traces` table**

OpenTelemetry log records captured from `ILogger` are mapped to the `traces` table in Application Insights. There is no `logs` table in Application Insights. The `requests` table stores incoming HTTP request spans. The `customEvents` table stores custom events tracked via `TelemetryClient.TrackEvent()` (classic SDK).

</details>

---

## Question 7 --- Connection String Priority

You configure the Application Insights connection string in both the `APPLICATIONINSIGHTS_CONNECTION_STRING` environment variable and in `appsettings.json`. Which one takes precedence?

- A) appsettings.json always takes precedence
- B) The environment variable takes precedence
- C) The last one configured in code takes precedence
- D) An error is thrown due to conflicting configuration

<details>
<summary>Answer</summary>

**B) The environment variable takes precedence**

The Azure Monitor OpenTelemetry Distro checks for the connection string in this priority order: (1) `APPLICATIONINSIGHTS_CONNECTION_STRING` environment variable, (2) configuration (appsettings.json), (3) code-based configuration. The environment variable takes highest precedence, which is useful for overriding in different deployment environments.

</details>

---

## Question 8 --- Registering Custom Instrumentation

You create a custom `ActivitySource` named `"MyApp.Payments"` and a custom `Meter` named `"MyApp.PaymentMetrics"`. After deploying, no custom spans or metrics appear in Application Insights. What is the most likely cause?

- A) The connection string is missing
- B) The ActivitySource and Meter are not registered with `AddSource()` and `AddMeter()`
- C) Custom instrumentation requires Premium Application Insights
- D) The sampling ratio is set to 0

<details>
<summary>Answer</summary>

**B) The ActivitySource and Meter are not registered with `AddSource()` and `AddMeter()`**

OpenTelemetry only collects telemetry from registered sources. You must call `.WithTracing(t => t.AddSource("MyApp.Payments"))` and `.WithMetrics(m => m.AddMeter("MyApp.PaymentMetrics"))` to register your custom instrumentation. Without registration, the telemetry is generated but not exported. There is no Premium Application Insights tier. If the connection string were missing, no telemetry at all would appear.

</details>

---

## Question 9 --- Distributed Tracing Correlation

In Application Insights, you query the `requests` table and see an `operation_Id` value. What does this value correspond to in OpenTelemetry?

- A) SpanId
- B) TraceId
- C) ParentSpanId
- D) InstrumentationKey

<details>
<summary>Answer</summary>

**B) TraceId**

The `operation_Id` field in Application Insights corresponds to the OpenTelemetry TraceId. It is shared across all spans (requests, dependencies) that belong to the same distributed trace. `SpanId` maps to the `id` field. `ParentSpanId` maps to `operation_ParentId`. InstrumentationKey is a connection property, not a correlation field.

</details>

---

## Question 10 --- Azure Functions OpenTelemetry

You are instrumenting an Azure Function with OpenTelemetry. Which development model should you use for full OpenTelemetry support?

- A) In-process model with Microsoft.NET.Sdk.Functions
- B) Isolated worker model with Microsoft.Azure.Functions.Worker
- C) Either model supports OpenTelemetry equally
- D) Azure Functions do not support OpenTelemetry

<details>
<summary>Answer</summary>

**B) Isolated worker model with Microsoft.Azure.Functions.Worker**

The isolated worker model provides full support for OpenTelemetry because the function runs in a separate process with its own `HostBuilder`, allowing standard OpenTelemetry configuration. The in-process model does not fully support OpenTelemetry due to its tight coupling with the Functions host runtime. Azure Functions do support OpenTelemetry, but only through the isolated model.

</details>
```

### Step 5.5: Write `07-observability/01-opentelemetry/hands-on-lab.md`

- [ ] Write `07-observability/01-opentelemetry/hands-on-lab.md` with the following content:

```markdown
# Hands-On Lab --- OpenTelemetry for Azure Monitor

## Prerequisites

- .NET 8 SDK installed
- Azure CLI installed and configured (`az login`)
- An active Azure subscription
- A terminal (bash, zsh, or PowerShell)

### Initial Setup

```bash
RESOURCE_GROUP="ai200-otel-lab"
LOCATION="eastus"

az group create --name $RESOURCE_GROUP --location $LOCATION
```

---

## Lab 1: Instrument an ASP.NET Core App with OpenTelemetry

### Objective

Create an ASP.NET Core web API, add the Azure Monitor OpenTelemetry Distro, and verify telemetry flows to Application Insights.

### Step 1.1: Create an Application Insights Resource

```bash
AI_NAME="ai200-otel-insights"

az monitor app-insights component create \
  --app $AI_NAME \
  --location $LOCATION \
  --resource-group $RESOURCE_GROUP \
  --application-type web

# Get the connection string
AI_CONNECTION=$(az monitor app-insights component show \
  --app $AI_NAME --resource-group $RESOURCE_GROUP \
  --query connectionString -o tsv)

echo "Connection String: $AI_CONNECTION"
```

### Step 1.2: Create the ASP.NET Core Project

```bash
mkdir -p /tmp/otel-lab && cd /tmp/otel-lab
dotnet new webapi -n OTelDemo --no-https
cd OTelDemo
dotnet add package Azure.Monitor.OpenTelemetry.AspNetCore
```

### Step 1.3: Configure OpenTelemetry

Replace `Program.cs` with:

```csharp
using System.Diagnostics;
using System.Diagnostics.Metrics;
using Azure.Monitor.OpenTelemetry.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add OpenTelemetry with Azure Monitor
builder.Services.AddOpenTelemetry()
    .UseAzureMonitor()
    .WithTracing(tracing =>
    {
        tracing.AddSource("OTelDemo.WeatherService");
    })
    .WithMetrics(metrics =>
    {
        metrics.AddMeter("OTelDemo.Metrics");
    })
    .ConfigureResource(resource =>
    {
        resource.AddService("OTelDemo", serviceVersion: "1.0.0");
    });

var app = builder.Build();

// Custom ActivitySource and Meter
var activitySource = new ActivitySource("OTelDemo.WeatherService");
var meter = new Meter("OTelDemo.Metrics");
var forecastCounter = meter.CreateCounter<long>("otel_demo.forecasts.generated", "forecasts");
var forecastDuration = meter.CreateHistogram<double>("otel_demo.forecasts.duration", "ms");

app.MapGet("/weatherforecast", () =>
{
    var stopwatch = Stopwatch.StartNew();

    // Create a custom span
    using var activity = activitySource.StartActivity("GenerateForecast");
    activity?.SetTag("forecast.days", 5);

    var forecast = Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast(
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            "Summary"
        )).ToArray();

    activity?.SetTag("forecast.count", forecast.Length);
    activity?.AddEvent(new ActivityEvent("ForecastGenerated"));

    stopwatch.Stop();

    // Record metrics
    forecastCounter.Add(1);
    forecastDuration.Record(stopwatch.Elapsed.TotalMilliseconds);

    return forecast;
});

app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary);
```

### Step 1.4: Run the Application

```bash
export APPLICATIONINSIGHTS_CONNECTION_STRING="$AI_CONNECTION"
dotnet run --urls "http://localhost:5050"
```

In a separate terminal, generate some traffic:

```bash
# Send 10 requests
for i in {1..10}; do
  curl -s http://localhost:5050/weatherforecast > /dev/null
  echo "Request $i sent"
done
```

**Expected output:**
```
Request 1 sent
Request 2 sent
...
Request 10 sent
```

### Step 1.5: Verify Telemetry in Application Insights

Wait 2-3 minutes for telemetry to appear, then query:

```bash
# Check if requests are flowing (via Azure CLI)
az monitor app-insights query --app $AI_NAME --resource-group $RESOURCE_GROUP \
  --analytics-query "requests | take 5 | project timestamp, name, duration, resultCode"
```

**Expected output (after telemetry arrives):**
```json
{
  "tables": [
    {
      "rows": [
        ["2026-01-15T10:00:00Z", "GET /weatherforecast", 12.5, "200"],
        ...
      ]
    }
  ]
}
```

### Step 1.6: Query Custom Metrics

```bash
az monitor app-insights query --app $AI_NAME --resource-group $RESOURCE_GROUP \
  --analytics-query "customMetrics | where name startswith 'otel_demo' | summarize count() by name"
```

---

## Lab 2: Distributed Tracing Across Services

### Objective

Create two services that communicate via HTTP and observe distributed trace correlation in Application Insights.

### Step 2.1: Create a Second Service (Backend)

```bash
cd /tmp/otel-lab
dotnet new webapi -n OTelBackend --no-https
cd OTelBackend
dotnet add package Azure.Monitor.OpenTelemetry.AspNetCore
```

Replace `Program.cs`:

```csharp
using System.Diagnostics;
using Azure.Monitor.OpenTelemetry.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenTelemetry()
    .UseAzureMonitor()
    .WithTracing(t => t.AddSource("OTelDemo.Backend"))
    .ConfigureResource(r => r.AddService("OTelDemo-Backend", serviceVersion: "1.0.0"));

var app = builder.Build();
var source = new ActivitySource("OTelDemo.Backend");

app.MapGet("/api/data", () =>
{
    using var activity = source.StartActivity("FetchData");
    activity?.SetTag("data.source", "database");

    // Simulate database call
    Thread.Sleep(Random.Shared.Next(10, 50));

    return new { Value = "Hello from backend", Timestamp = DateTime.UtcNow };
});

app.Run();
```

### Step 2.2: Update the Frontend to Call the Backend

Update `OTelDemo/Program.cs` to add an HTTP call:

```csharp
// Add HttpClient (before app.Build())
builder.Services.AddHttpClient("Backend", client =>
{
    client.BaseAddress = new Uri("http://localhost:5051");
});

// Add a new endpoint (after existing /weatherforecast)
app.MapGet("/distributed", async (IHttpClientFactory httpFactory) =>
{
    using var activity = activitySource.StartActivity("DistributedOperation");

    var client = httpFactory.CreateClient("Backend");
    var response = await client.GetFromJsonAsync<object>("/api/data");

    activity?.SetTag("backend.response", "success");

    return new { Frontend = "OTelDemo", BackendData = response };
});
```

### Step 2.3: Run Both Services and Test

```bash
# Terminal 1: Backend
cd /tmp/otel-lab/OTelBackend
export APPLICATIONINSIGHTS_CONNECTION_STRING="$AI_CONNECTION"
dotnet run --urls "http://localhost:5051"

# Terminal 2: Frontend
cd /tmp/otel-lab/OTelDemo
export APPLICATIONINSIGHTS_CONNECTION_STRING="$AI_CONNECTION"
dotnet run --urls "http://localhost:5050"

# Terminal 3: Test
curl http://localhost:5050/distributed
```

### Step 2.4: Verify Distributed Trace Correlation

```bash
# Query for correlated requests and dependencies
az monitor app-insights query --app $AI_NAME --resource-group $RESOURCE_GROUP \
  --analytics-query "
    requests
    | where name contains 'distributed'
    | project operation_Id, cloud_RoleName, name, duration
    | join kind=inner (dependencies | project operation_Id, cloud_RoleName, name, duration) on operation_Id
    | take 5"
```

Both the frontend request and the backend dependency should share the same `operation_Id` (trace ID).

---

## Cleanup

```bash
az group delete --name $RESOURCE_GROUP --yes --no-wait
rm -rf /tmp/otel-lab
echo "Cleanup initiated."
```

---

## Lab Summary

| Lab | Key Skills Practiced |
|-----|---------------------|
| Lab 1 | OpenTelemetry distro setup, custom spans, custom metrics, telemetry verification |
| Lab 2 | Distributed tracing across services, W3C TraceContext correlation, Application Map |
```

### Step 5.6: Write `07-observability/01-opentelemetry/code-examples/OpenTelemetrySetup.cs`

- [ ] Create directory `07-observability/01-opentelemetry/code-examples/` if it does not exist and write `OpenTelemetrySetup.cs`:

```csharp
// OpenTelemetrySetup.cs
// Complete OpenTelemetry configuration for an ASP.NET Core application
// sending telemetry to Azure Monitor (Application Insights)

using System.Diagnostics;
using System.Diagnostics.Metrics;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using OpenTelemetry.Trace;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;

namespace OTelExample;

/// <summary>
/// Custom ActivitySource for distributed tracing.
/// Define one per logical service component.
/// </summary>
public static class Telemetry
{
    public const string ServiceName = "MyApp.OrderService";
    public const string ServiceVersion = "1.0.0";

    // ActivitySource for custom spans (traces)
    public static readonly ActivitySource ActivitySource = new(ServiceName);

    // Meter for custom metrics
    public static readonly Meter Meter = new("MyApp.Metrics");

    // Instruments
    public static readonly Counter<long> OrdersProcessed =
        Meter.CreateCounter<long>("myapp.orders.processed", "orders", "Total orders processed");

    public static readonly Histogram<double> OrderDuration =
        Meter.CreateHistogram<double>("myapp.orders.duration", "ms", "Order processing time");

    public static readonly UpDownCounter<int> ActiveOrders =
        Meter.CreateUpDownCounter<int>("myapp.orders.active", "orders", "Currently processing");
}

/// <summary>
/// Extension method to configure OpenTelemetry with Azure Monitor.
/// Call from Program.cs: builder.Services.AddAppTelemetry();
/// </summary>
public static class TelemetryExtensions
{
    public static IServiceCollection AddAppTelemetry(this IServiceCollection services)
    {
        services.AddOpenTelemetry()
            .UseAzureMonitor()  // Sends to Application Insights via connection string
            .WithTracing(tracing =>
            {
                // Register custom ActivitySources
                tracing.AddSource(Telemetry.ServiceName);

                // Configure sampling (25% of traces)
                tracing.SetSampler(
                    new ParentBasedSampler(new TraceIdRatioBasedSampler(0.25)));
            })
            .WithMetrics(metrics =>
            {
                // Register custom Meters
                metrics.AddMeter("MyApp.Metrics");
            })
            .ConfigureResource(resource =>
            {
                // Set service identity for Application Map
                resource.AddService(
                    serviceName: Telemetry.ServiceName,
                    serviceVersion: Telemetry.ServiceVersion,
                    serviceInstanceId: Environment.MachineName);
            });

        return services;
    }
}

/// <summary>
/// Example usage in a service class demonstrating custom spans and metrics.
/// </summary>
public class OrderService
{
    private readonly ILogger<OrderService> _logger;

    public OrderService(ILogger<OrderService> logger) => _logger = logger;

    public async Task<OrderResult> ProcessOrderAsync(OrderRequest request)
    {
        // Create a custom span (child of the current span from the HTTP request)
        using var activity = Telemetry.ActivitySource.StartActivity("ProcessOrder");

        // Add business-relevant attributes to the span
        activity?.SetTag("order.id", request.OrderId);
        activity?.SetTag("order.customer_id", request.CustomerId);
        activity?.SetTag("order.amount", request.Amount);

        Telemetry.ActiveOrders.Add(1);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            // Structured logging --- parameters become custom dimensions in App Insights
            _logger.LogInformation("Processing order {OrderId} for customer {CustomerId}",
                request.OrderId, request.CustomerId);

            // Add a span event (point-in-time annotation)
            activity?.AddEvent(new ActivityEvent("ValidationStarted"));

            await ValidateOrderAsync(request);
            activity?.AddEvent(new ActivityEvent("ValidationCompleted"));

            var result = await SaveOrderAsync(request);

            activity?.SetTag("order.status", "completed");
            return result;
        }
        catch (Exception ex)
        {
            // Mark the span as errored
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            _logger.LogError(ex, "Failed to process order {OrderId}", request.OrderId);
            throw;
        }
        finally
        {
            stopwatch.Stop();
            Telemetry.ActiveOrders.Add(-1);
            Telemetry.OrdersProcessed.Add(1,
                new KeyValuePair<string, object?>("order.type", request.Type));
            Telemetry.OrderDuration.Record(stopwatch.Elapsed.TotalMilliseconds,
                new KeyValuePair<string, object?>("order.type", request.Type));
        }
    }

    private Task ValidateOrderAsync(OrderRequest request) => Task.Delay(10);
    private Task<OrderResult> SaveOrderAsync(OrderRequest request)
        => Task.FromResult(new OrderResult(request.OrderId, "Completed"));
}

public record OrderRequest(string OrderId, string CustomerId, decimal Amount, string Type);
public record OrderResult(string OrderId, string Status);
```

### Step 5.7: Commit OpenTelemetry content

- [ ] Stage and commit all files in `07-observability/01-opentelemetry/`:
  ```
  git add 07-observability/01-opentelemetry/
  git commit -m "Add OpenTelemetry for Azure Monitor topic (AI-200 chunk 4)"
  ```

---

## Task 6: Logs/Metrics/Analysis Reshape --- KQL and Workbooks Focus

### Context
Rewrite `07-observability/02-logs-metrics-analysis/` to shift from App Insights SDK focus to a KQL-first approach. Add KQL query depth (summarize, render, join, mv-expand, dynamic columns), Azure Monitor Workbooks, alert rules, and action groups. De-emphasize SDK instrumentation (now in OpenTelemetry topic).

### Step 6.1: Write `07-observability/02-logs-metrics-analysis/README.md`

- [ ] Write `07-observability/02-logs-metrics-analysis/README.md` with the following content:

```markdown
# Logs, Metrics, and Analysis

## Overview

Azure Monitor provides a unified platform for collecting, analyzing, and acting on telemetry data. This topic focuses on the query and analysis side --- KQL (Kusto Query Language) for deep log analysis, Azure Monitor Workbooks for interactive dashboards, and alert rules for proactive monitoring. The instrumentation side (how telemetry gets into Azure Monitor) is covered in the OpenTelemetry topic.

## Learning Objectives

After completing this topic, you will be able to:

- Write advanced KQL queries using summarize, render, join, mv-expand, and dynamic column parsing
- Create Azure Monitor Workbooks with parameters, tiles, and linked queries
- Configure alert rules (metric, log, activity log) with action groups
- Query Application Insights data across requests, dependencies, exceptions, and traces tables
- Use Live Metrics for real-time monitoring during deployments and incidents
- Design monitoring strategies that combine metrics (fast, cheap) with logs (rich, queryable)

## Exam Relevance (AI-200)

- **Medium-high weight** --- KQL queries appear in code-based exam questions
- Expect questions on KQL operators (summarize, join, mv-expand), alert rule configuration, and Workbook features
- Know the difference between metric alerts, log alerts, and activity log alerts

## Prerequisites

- Azure subscription with Application Insights resource (workspace-based)
- Familiarity with Application Insights telemetry types
- Basic understanding of monitoring concepts

## Files in This Topic

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes on KQL, Workbooks, and alerting |
| [cheat-sheet.md](cheat-sheet.md) | KQL operator reference, alert configuration, Workbook patterns |
| [practice-questions.md](practice-questions.md) | 10 multiple-choice questions with detailed explanations |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step labs for KQL queries and alert configuration |
| [code-examples/](code-examples/) | KQL query examples for common analysis scenarios |
```

### Step 6.2: Write `07-observability/02-logs-metrics-analysis/notes.md`

- [ ] Write `07-observability/02-logs-metrics-analysis/notes.md` with the following content:

```markdown
# Logs, Metrics, and Analysis --- Study Notes

## 1. Azure Monitor Data Platform

### Metrics vs Logs

| Aspect | Metrics | Logs |
|--------|---------|------|
| **Data type** | Numerical values at regular intervals | Structured event records |
| **Storage** | Time-series database | Log Analytics workspace |
| **Latency** | Near real-time (< 1 minute) | Minutes (ingestion + indexing) |
| **Query language** | Metric Explorer (visual) | KQL (text-based) |
| **Cost** | Lower (included for platform metrics) | Higher (per GB ingested) |
| **Retention** | 93 days (platform metrics) | 30-730 days (configurable) |
| **Best for** | Dashboards, fast alerts, trend analysis | Deep investigation, correlation, root cause analysis |

### When to Use Metrics

- Real-time dashboards and monitoring
- Threshold-based alerts (CPU > 80%)
- Trend analysis over time
- Low-latency detection (< 1 minute)

### When to Use Logs

- Detailed root-cause investigation
- Correlation across services (distributed tracing)
- Complex queries with joins and aggregations
- Long-term data retention and compliance
- Flexible ad-hoc analysis

---

## 2. KQL (Kusto Query Language) Deep Dive

### Essential Operators

#### where --- Filter Rows

```kql
requests
| where timestamp > ago(1h)
| where resultCode == "500"
| where duration > 1000
```

#### project --- Select and Rename Columns

```kql
requests
| project timestamp, name, duration, resultCode
| project-rename url = name, responseTime = duration
```

#### extend --- Add Calculated Columns

```kql
requests
| extend durationSeconds = duration / 1000.0
| extend isSlowRequest = duration > 2000
| extend dayOfWeek = dayofweek(timestamp)
```

#### summarize --- Aggregate Data

The most powerful KQL operator for analysis:

```kql
// Count requests per hour
requests
| summarize requestCount = count() by bin(timestamp, 1h)

// Average duration by endpoint
requests
| summarize avgDuration = avg(duration),
            p95Duration = percentile(duration, 95),
            requestCount = count()
  by name

// Multiple aggregations
requests
| summarize
    totalRequests = count(),
    failedRequests = countif(resultCode startswith "5"),
    avgDuration = avg(duration),
    maxDuration = max(duration),
    p99Duration = percentile(duration, 99)
  by bin(timestamp, 1h)
```

**Key aggregation functions:**
- `count()` --- total rows
- `countif(predicate)` --- conditional count
- `sum(column)` --- sum of values
- `avg(column)` --- average
- `min(column)`, `max(column)` --- min/max
- `percentile(column, N)` --- Nth percentile
- `dcount(column)` --- distinct count
- `make_list(column)` --- collect into array
- `make_set(column)` --- collect unique values into array

#### render --- Visualize Results

```kql
// Time chart
requests
| summarize count() by bin(timestamp, 1h)
| render timechart

// Bar chart
requests
| summarize count() by name
| render barchart

// Pie chart
requests
| summarize count() by resultCode
| render piechart
```

**Supported render types:** `timechart`, `barchart`, `columnchart`, `piechart`, `scatterchart`, `areachart`, `table`

#### join --- Combine Tables

```kql
// Inner join: requests with their exceptions
requests
| where resultCode startswith "5"
| join kind=inner (
    exceptions
    | project operation_Id, exceptionType = type, exceptionMessage = outerMessage
  ) on operation_Id

// Left outer join: all requests, with exceptions where they exist
requests
| join kind=leftouter (
    exceptions
    | project operation_Id, exceptionType = type
  ) on operation_Id
```

**Join kinds:**
- `inner` --- only matching rows from both sides
- `leftouter` --- all left rows, matching right rows (nulls for no match)
- `rightouter` --- all right rows, matching left rows
- `fullouter` --- all rows from both sides
- `leftanti` --- left rows with NO match in right
- `leftsemi` --- left rows WITH a match in right (no right columns)

#### mv-expand --- Expand Arrays

Expand multi-value (array) properties into separate rows:

```kql
// Expand custom dimensions
traces
| extend parsedDimensions = todynamic(customDimensions)
| mv-expand parsedDimensions
| project timestamp, message, key = tostring(bag_keys(parsedDimensions)[0])

// Expand an array property
customEvents
| extend items = todynamic(customDimensions.Items)
| mv-expand items
| project timestamp, name, item = tostring(items)
```

#### Dynamic Columns and todynamic()

Parse JSON strings into queryable dynamic objects:

```kql
// Parse custom dimensions
requests
| extend parsed = todynamic(customDimensions)
| extend userId = tostring(parsed.UserId)
| extend orderAmount = todouble(parsed.OrderAmount)
| where orderAmount > 100
| summarize count() by userId

// Access nested JSON
traces
| where message contains "order"
| extend details = todynamic(customDimensions)
| extend orderId = tostring(details.OrderId)
| extend status = tostring(details.Status)
| summarize count() by status
```

### Advanced Query Patterns

#### Error Rate Over Time

```kql
requests
| summarize
    total = count(),
    errors = countif(resultCode startswith "5")
  by bin(timestamp, 5m)
| extend errorRate = round(100.0 * errors / total, 2)
| render timechart
```

#### Slow Dependency Detection

```kql
dependencies
| where timestamp > ago(1h)
| summarize
    avgDuration = avg(duration),
    p95Duration = percentile(duration, 95),
    failureRate = round(100.0 * countif(success == false) / count(), 2)
  by target, type
| order by p95Duration desc
```

#### End-to-End Transaction Trace

```kql
// Find all telemetry for a specific operation
let operationId = "abc123";
union requests, dependencies, exceptions, traces
| where operation_Id == operationId
| project timestamp, itemType, name, duration, resultCode, message
| order by timestamp asc
```

#### Funnel Analysis (User Journey)

```kql
let step1 = customEvents | where name == "PageView_Home" | project operation_Id;
let step2 = customEvents | where name == "PageView_Product" | project operation_Id;
let step3 = customEvents | where name == "AddToCart" | project operation_Id;
let step4 = customEvents | where name == "Purchase" | project operation_Id;
print Step1 = toscalar(step1 | dcount(operation_Id)),
      Step2 = toscalar(step2 | join kind=inner step1 on operation_Id | dcount(operation_Id)),
      Step3 = toscalar(step3 | join kind=inner step2 on operation_Id | dcount(operation_Id)),
      Step4 = toscalar(step4 | join kind=inner step3 on operation_Id | dcount(operation_Id))
```

---

## 3. Application Insights Tables

### Key Tables

| Table | Content | Common Queries |
|-------|---------|---------------|
| `requests` | Incoming HTTP requests | Error rates, slow endpoints, throughput |
| `dependencies` | Outgoing calls (HTTP, SQL, etc.) | Slow dependencies, failure rates |
| `exceptions` | Caught and unhandled exceptions | Top exceptions, exception trends |
| `traces` | Log messages (ILogger, TrackTrace) | Error logs, debug messages |
| `customEvents` | Application-defined events | User actions, business events |
| `customMetrics` | Application-defined metrics | Custom counters, gauges |
| `pageViews` | Browser-side page loads | User journey, page performance |
| `availabilityResults` | Availability test results | Uptime, response times |
| `performanceCounters` | Server performance data | CPU, memory, GC |
| `browserTimings` | Browser-side performance | DOM load, network time |

### Correlation Fields

| Field | Description | Use |
|-------|-------------|-----|
| `operation_Id` | Trace ID (shared across a distributed trace) | Join across tables |
| `operation_ParentId` | Parent span ID | Build call hierarchy |
| `operation_Name` | Name of the root operation | Group related telemetry |
| `cloud_RoleName` | Service name | Filter by microservice |
| `cloud_RoleInstance` | Server instance | Filter by instance |

---

## 4. Live Metrics

- Real-time telemetry with ~1-second latency
- Displays: request rate, failure rate, dependency rate, exceptions, CPU, memory
- Supports filtering by specific operations or instances
- Does **not count against billing** --- data is streamed, not stored
- Use cases: monitoring live deployments, incident response, validating instrumentation
- Accessible from the Application Insights resource in the Azure portal

---

## 5. Azure Monitor Workbooks

### What are Workbooks?

Workbooks are interactive reports that combine text, KQL queries, metrics, and parameters into flexible dashboards. They are saved within the Application Insights or Azure Monitor resource.

### Workbook Components

| Component | Description |
|-----------|-------------|
| **Text** | Markdown-formatted explanatory text |
| **Query** | KQL query with visualization (table, chart, grid) |
| **Metric** | Azure Monitor metric with chart rendering |
| **Parameter** | Interactive dropdowns, time ranges, text inputs |
| **Link/Tab** | Navigate between sections or to other Workbooks |
| **Group** | Container for organizing components |

### Parameters

Parameters make Workbooks interactive:

```
// Time range parameter --- type: Time range
// Name: TimeRange
// Default: Last 24 hours

// Dropdown parameter from KQL query
// Name: EndpointFilter
// Type: Query
// Query:
requests
| distinct name
| order by name asc
```

Parameters are referenced in queries using curly braces: `{TimeRange:start}`, `{TimeRange:end}`, `{EndpointFilter}`

### Workbook Query Example

```kql
// Used inside a Workbook with TimeRange and EndpointFilter parameters
requests
| where timestamp between ({TimeRange:start} .. {TimeRange:end})
| where name == "{EndpointFilter}" or "{EndpointFilter}" == "All"
| summarize
    requests = count(),
    failures = countif(resultCode startswith "5"),
    avgDuration = avg(duration)
  by bin(timestamp, {TimeRange:grain})
| render timechart
```

### Tiles (Grid Visualization)

Workbooks support grid visualizations that act as tiles:

```kql
// Status tile showing service health
requests
| summarize
    totalRequests = count(),
    errorRate = round(100.0 * countif(resultCode startswith "5") / count(), 2),
    avgDuration = round(avg(duration), 0),
    p95Duration = round(percentile(duration, 95), 0)
  by cloud_RoleName
```

Configure the grid with conditional formatting (green/yellow/red based on error rate thresholds).

### Workbook Templates

Azure provides built-in templates:
- **Failure Analysis** --- top failing requests, exceptions, dependencies
- **Performance** --- request duration, dependency performance
- **Usage** --- user sessions, page views, custom events
- **Availability** --- uptime, response times across regions

---

## 6. Alert Rules

### Alert Rule Types

| Type | Signal Source | Example | Evaluation |
|------|-------------|---------|-----------|
| **Metric alert** | Platform/custom metric | CPU > 80% for 5 minutes | Every 1 minute |
| **Log alert** | KQL query result | Error count > 10 in 5 min | Configurable (1 min - 1 day) |
| **Activity log alert** | Azure activity log | VM deallocated, deployment failed | Real-time |
| **Smart detection** | ML anomaly detection | Response time degradation | Automatic |

### Metric Alerts

```bash
# Create a metric alert for high error rate
az monitor metrics alert create \
  --name "HighErrorRate" \
  --resource-group myRG \
  --scopes "/subscriptions/.../resourceGroups/myRG/providers/microsoft.insights/components/myAppInsights" \
  --condition "avg requests/failed > 10" \
  --window-size 5m \
  --evaluation-frequency 1m \
  --severity 2 \
  --action "/subscriptions/.../resourceGroups/myRG/providers/microsoft.insights/actionGroups/myActionGroup"
```

**Static vs Dynamic thresholds:**
- **Static**: Fixed threshold (e.g., > 80%)
- **Dynamic**: ML-based, adapts to historical patterns --- detects anomalies without manual threshold tuning

### Log Alerts

```bash
# Create a log alert for exceptions
az monitor scheduled-query create \
  --name "HighExceptionRate" \
  --resource-group myRG \
  --scopes "/subscriptions/.../resourceGroups/myRG/providers/microsoft.insights/components/myAppInsights" \
  --condition "count > 10" \
  --condition-query "exceptions | where timestamp > ago(5m) | summarize count()" \
  --window-size 5 \
  --evaluation-frequency 5 \
  --severity 2 \
  --action "/subscriptions/.../actionGroups/myActionGroup"
```

### Activity Log Alerts

```bash
# Alert when a resource is deleted
az monitor activity-log alert create \
  --name "ResourceDeleted" \
  --resource-group myRG \
  --scope "/subscriptions/.../resourceGroups/myRG" \
  --condition category=Administrative and operationName=Microsoft.Resources/deployments/delete \
  --action-group "/subscriptions/.../actionGroups/myActionGroup"
```

### Action Groups

Action groups define what happens when an alert fires:

| Action Type | Description |
|-------------|-------------|
| **Email/SMS** | Send notifications to specified recipients |
| **Azure Function** | Invoke a serverless function |
| **Logic App** | Trigger a Logic App workflow |
| **Webhook** | Call a custom HTTP endpoint |
| **ITSM** | Create a ticket in ITSM system |
| **Automation Runbook** | Run an Azure Automation runbook |
| **Event Hub** | Stream alerts to Event Hubs |

```bash
# Create an action group
az monitor action-group create \
  --name "CriticalAlerts" \
  --resource-group myRG \
  --short-name "Critical" \
  --action email admin admin@example.com \
  --action webhook ops-webhook "https://ops.example.com/alerts"
```

### Alert Severity Levels

| Severity | Name | Use Case |
|----------|------|----------|
| 0 | Critical | Service down, data loss |
| 1 | Error | Significant degradation |
| 2 | Warning | Potential issue detected |
| 3 | Informational | Noteworthy but not urgent |
| 4 | Verbose | Diagnostic information |

---

## 7. Diagnostic Settings

### Exporting Data

Diagnostic settings route platform logs and metrics to destinations:

| Destination | Use Case |
|-------------|----------|
| **Log Analytics workspace** | KQL queries, long-term analysis |
| **Storage account** | Long-term archival, compliance |
| **Event Hub** | Stream to external systems (SIEM, Splunk) |
| **Partner solution** | Datadog, Elastic, etc. |

```bash
# Send App Insights data to a storage account and event hub
az monitor diagnostic-settings create \
  --name "export-settings" \
  --resource "/subscriptions/.../resourceGroups/myRG/providers/microsoft.insights/components/myApp" \
  --storage-account "/subscriptions/.../storageAccounts/myStorage" \
  --event-hub-rule "/subscriptions/.../authorizationRules/RootManageSharedAccessKey" \
  --logs '[{"categoryGroup":"allLogs","enabled":true}]' \
  --metrics '[{"category":"AllMetrics","enabled":true}]'
```

---

## 8. Data Retention

| Tier | Default Retention | Maximum |
|------|------------------|---------|
| Application Insights | 90 days | 730 days (2 years) |
| Log Analytics workspace | 30 days | 730 days |
| Platform metrics | 93 days | 93 days |

- Retention beyond default incurs additional cost
- Different tables can have different retention periods
- Use diagnostic settings to archive to storage for compliance beyond 730 days
```

### Step 6.3: Write `07-observability/02-logs-metrics-analysis/cheat-sheet.md`

- [ ] Write `07-observability/02-logs-metrics-analysis/cheat-sheet.md` with the following content:

```markdown
# Cheat Sheet --- Logs, Metrics, and Analysis

## KQL Operator Quick Reference

| Operator | Purpose | Example |
|----------|---------|---------|
| `where` | Filter rows | `where resultCode == "500"` |
| `project` | Select columns | `project timestamp, name, duration` |
| `extend` | Add calculated columns | `extend seconds = duration / 1000` |
| `summarize` | Aggregate | `summarize count() by name` |
| `order by` | Sort | `order by duration desc` |
| `take` / `limit` | Return N rows | `take 10` |
| `join` | Combine tables | `join kind=inner (table) on key` |
| `render` | Visualize | `render timechart` |
| `mv-expand` | Expand arrays | `mv-expand items` |
| `union` | Combine result sets | `union requests, dependencies` |
| `let` | Define variables | `let threshold = 1000` |
| `distinct` | Unique values | `distinct name` |
| `top` | Top N by column | `top 10 by duration desc` |
| `count` | Count rows | `requests | count` |
| `parse` | Extract from strings | `parse message with "Order " orderId " status " status` |

## summarize Aggregation Functions

| Function | Description |
|----------|-------------|
| `count()` | Total row count |
| `countif(predicate)` | Conditional count |
| `dcount(column)` | Distinct count |
| `sum(column)` | Sum |
| `avg(column)` | Average |
| `min(column)` / `max(column)` | Min/Max |
| `percentile(column, N)` | Nth percentile |
| `stdev(column)` | Standard deviation |
| `make_list(column)` | Collect into array |
| `make_set(column)` | Collect unique into array |
| `arg_max(column, *)` | Row with max value |
| `arg_min(column, *)` | Row with min value |

## Time Functions

| Function | Description | Example |
|----------|-------------|---------|
| `ago(timespan)` | Relative time | `ago(1h)`, `ago(7d)` |
| `now()` | Current UTC time | `now()` |
| `bin(column, size)` | Time bucketing | `bin(timestamp, 5m)` |
| `startofday()` | Start of day | `startofday(timestamp)` |
| `datetime_diff()` | Time difference | `datetime_diff('minute', t1, t2)` |
| `format_datetime()` | Format output | `format_datetime(timestamp, 'yyyy-MM-dd')` |

## join Kinds

| Kind | Behavior |
|------|----------|
| `inner` | Only matching rows |
| `leftouter` | All left + matching right |
| `rightouter` | Matching left + all right |
| `fullouter` | All from both sides |
| `leftanti` | Left rows with NO match |
| `leftsemi` | Left rows WITH match (no right cols) |

## render Types

| Type | Best For |
|------|----------|
| `timechart` | Time-series data |
| `barchart` | Categorical comparison |
| `columnchart` | Vertical bar comparison |
| `piechart` | Proportions |
| `scatterchart` | Correlation |
| `areachart` | Cumulative time-series |
| `table` | Raw data |

## Application Insights Key Tables

| Table | Content |
|-------|---------|
| `requests` | Incoming HTTP requests |
| `dependencies` | Outgoing calls |
| `exceptions` | Exceptions |
| `traces` | Log messages |
| `customEvents` | Custom events |
| `customMetrics` | Custom metrics |
| `pageViews` | Browser page loads |
| `availabilityResults` | Ping test results |

## Alert Types Quick Reference

| Alert Type | Signal | Evaluation | Use Case |
|-----------|--------|-----------|----------|
| Metric | Platform/custom metrics | 1 min | CPU > 80% |
| Log | KQL query result | 1 min - 1 day | Error count > threshold |
| Activity Log | Resource events | Real-time | VM deleted |
| Smart Detection | ML anomaly | Automatic | Response time degradation |

## Alert Severity

| Level | Name | Example |
|-------|------|---------|
| 0 | Critical | Service down |
| 1 | Error | High error rate |
| 2 | Warning | Slow response time |
| 3 | Informational | Scaling event |
| 4 | Verbose | Diagnostic info |

## Action Group Actions

| Action | Description |
|--------|-------------|
| Email/SMS | Notifications |
| Azure Function | Serverless handler |
| Logic App | Workflow trigger |
| Webhook | Custom HTTP endpoint |
| ITSM | Ticket creation |
| Automation Runbook | Azure Automation |
| Event Hub | Stream to external |

## CLI Commands

```bash
# Create action group
az monitor action-group create --name myAG --resource-group myRG \
  --short-name myAG --action email admin admin@example.com

# Create metric alert
az monitor metrics alert create --name myAlert --resource-group myRG \
  --scopes <resource-id> --condition "avg requests/failed > 10" \
  --window-size 5m --evaluation-frequency 1m --severity 2

# Create log alert
az monitor scheduled-query create --name myLogAlert --resource-group myRG \
  --scopes <resource-id> --condition "count > 10" \
  --condition-query "exceptions | summarize count()" \
  --window-size 5 --evaluation-frequency 5 --severity 2

# Create diagnostic settings
az monitor diagnostic-settings create --name export \
  --resource <resource-id> \
  --storage-account <storage-id> \
  --logs '[{"categoryGroup":"allLogs","enabled":true}]'
```

## Common KQL Patterns

```kql
-- Error rate over time
requests | summarize errorRate = round(100.0 * countif(resultCode startswith "5") / count(), 2) by bin(timestamp, 5m)

-- Top 10 slowest endpoints
requests | summarize avg(duration) by name | top 10 by avg_duration desc

-- Exceptions with request context
exceptions | join kind=inner (requests) on operation_Id | project timestamp, type, outerMessage, url = name

-- Parse custom dimensions
traces | extend parsed = todynamic(customDimensions) | extend userId = tostring(parsed.UserId)
```

## Exam Gotchas

1. **Logs = KQL, Metrics = Metric Explorer** --- do not confuse the query approaches.
2. **Log alerts use KQL queries** --- metric alerts use threshold conditions.
3. **Dynamic thresholds** use ML --- no manual threshold configuration needed.
4. **Action groups** are reusable across multiple alert rules.
5. **Live Metrics do not count against billing** --- data is not stored.
6. **Ingestion sampling does NOT reduce network traffic** --- data is sent then dropped.
7. **Default retention is 90 days** for Application Insights, configurable up to 730 days.
8. **`mv-expand` creates new rows** from array elements --- row count increases.
9. **`join` default is `inner`** if kind is not specified.
10. **`bin()` is required for `render timechart`** --- it needs bucketed time data.
```

### Step 6.4: Write `07-observability/02-logs-metrics-analysis/practice-questions.md`

- [ ] Write `07-observability/02-logs-metrics-analysis/practice-questions.md` with the following content:

```markdown
# Practice Questions --- Logs, Metrics, and Analysis

## Question 1 --- KQL Operator for Aggregation

You need to calculate the average request duration and 95th percentile per endpoint over the last hour. Which KQL operator should you use?

- A) extend
- B) project
- C) summarize
- D) join

<details>
<summary>Answer</summary>

**C) summarize**

The `summarize` operator is used for aggregation in KQL. It supports functions like `avg()`, `percentile()`, `count()`, and grouping with `by`. Example: `requests | where timestamp > ago(1h) | summarize avgDuration = avg(duration), p95 = percentile(duration, 95) by name`. `extend` adds columns but does not aggregate. `project` selects columns. `join` combines tables.

</details>

---

## Question 2 --- Join Kind Selection

You want to find all requests that did NOT have any associated exceptions. Which join kind should you use?

- A) inner
- B) leftouter
- C) leftanti
- D) leftsemi

<details>
<summary>Answer</summary>

**C) leftanti**

`leftanti` returns rows from the left table that have NO matching rows in the right table. This is the correct join for finding requests without exceptions: `requests | join kind=leftanti (exceptions) on operation_Id`. `inner` returns only matching rows. `leftouter` returns all left rows with null-filled right columns where no match exists. `leftsemi` returns left rows that DO have a match.

</details>

---

## Question 3 --- mv-expand Usage

You have a `customEvents` table where the `customDimensions` column contains a JSON array property called `Tags`. You need to analyze each tag separately. Which KQL operator should you use?

- A) extend
- B) parse
- C) mv-expand
- D) project

<details>
<summary>Answer</summary>

**C) mv-expand**

`mv-expand` (multi-value expand) creates a separate row for each element in an array. First use `extend` to parse the JSON, then `mv-expand` to expand the array: `customEvents | extend tags = todynamic(customDimensions).Tags | mv-expand tags`. This creates one row per tag, allowing per-tag analysis with `summarize`.

</details>

---

## Question 4 --- Alert Type Selection

You need to create an alert that fires when the number of exceptions in Application Insights exceeds 50 in any 10-minute window. Which alert type should you use?

- A) Metric alert with static threshold
- B) Log alert with KQL query
- C) Activity log alert
- D) Smart detection alert

<details>
<summary>Answer</summary>

**B) Log alert with KQL query**

A log alert runs a KQL query at a configured frequency and fires when the result meets the condition. The query would be: `exceptions | where timestamp > ago(10m) | summarize count()` with a condition of `count > 50`. Metric alerts work with numeric metrics, not log data. Activity log alerts monitor resource lifecycle events. Smart detection is automatic and not configurable for specific thresholds.

</details>

---

## Question 5 --- Dynamic Threshold

You want to create a metric alert for CPU usage, but the normal baseline varies significantly by time of day. What should you configure?

- A) Static threshold set to 80%
- B) Dynamic threshold
- C) Log alert with a KQL query comparing to historical averages
- D) Smart detection

<details>
<summary>Answer</summary>

**B) Dynamic threshold**

Dynamic thresholds use machine learning to learn the metric's historical pattern and detect anomalies relative to that pattern. This handles time-of-day variation without manual threshold tuning. A static threshold would either miss anomalies during low-activity periods or fire false positives during peak periods. Smart detection works on Application Insights data, not generic platform metrics like CPU.

</details>

---

## Question 6 --- Workbook Parameters

You are building an Azure Monitor Workbook that allows users to filter data by time range and specific endpoint. What Workbook feature should you use?

- A) Variables
- B) Parameters
- C) Filters
- D) Bookmarks

<details>
<summary>Answer</summary>

**B) Parameters**

Workbook parameters provide interactive controls (time range pickers, dropdowns, text inputs) that users can change to filter the displayed data. Parameters are referenced in KQL queries using curly braces: `{TimeRange:start}`, `{EndpointFilter}`. Variables, Filters, and Bookmarks are not Workbook component types.

</details>

---

## Question 7 --- Distributed Trace Query

You need to find all telemetry items (requests, dependencies, exceptions, traces) associated with a specific distributed operation. Which KQL approach should you use?

- A) Query the `requests` table and filter by `name`
- B) Use `union` across tables and filter by `operation_Id`
- C) Use `join` on the `timestamp` column
- D) Query the `traces` table which contains all telemetry types

<details>
<summary>Answer</summary>

**B) Use `union` across tables and filter by `operation_Id`**

The `operation_Id` field is the distributed trace ID shared across all telemetry types. Using `union requests, dependencies, exceptions, traces | where operation_Id == "abc123"` retrieves all correlated telemetry. Filtering by `name` would miss dependencies and exceptions. Joining on `timestamp` would produce incorrect results. The `traces` table contains only log messages, not all telemetry.

</details>

---

## Question 8 --- Action Group Configuration

You create an alert rule for high error rates. When the alert fires, you need to: (1) send an email to the ops team, (2) trigger an Azure Function to create a Jira ticket, and (3) post to a Slack webhook. How many action groups do you need?

- A) Three action groups (one per action)
- B) One action group with three actions
- C) One action group per action type (email, function, webhook)
- D) Action groups only support one action type

<details>
<summary>Answer</summary>

**B) One action group with three actions**

A single action group can contain multiple actions of different types. You can configure email, Azure Function, and webhook actions within one action group and associate it with the alert rule. Action groups support multiple action types simultaneously and are reusable across alert rules.

</details>

---

## Question 9 --- Live Metrics Billing

Your team uses Live Metrics extensively during deployments to monitor real-time request rates and errors. How does this affect your Application Insights costs?

- A) Live Metrics data is billed at standard ingestion rates
- B) Live Metrics data is not stored and does not count against billing
- C) Live Metrics data is billed at a reduced rate
- D) Live Metrics are only available on Premium workspaces

<details>
<summary>Answer</summary>

**B) Live Metrics data is not stored and does not count against billing**

Live Metrics streams data in real-time (~1-second latency) without storing it. Since the data is not ingested into the Log Analytics workspace, there is no billing impact. This makes it ideal for real-time monitoring during deployments and incidents. Live Metrics is available on all Application Insights resources regardless of workspace tier.

</details>

---

## Question 10 --- Data Retention

Your compliance team requires Application Insights data to be retained for 2 years. What is the maximum retention period configurable in Application Insights?

- A) 90 days
- B) 365 days
- C) 730 days (2 years)
- D) Unlimited

<details>
<summary>Answer</summary>

**C) 730 days (2 years)**

Workspace-based Application Insights resources can retain data for up to 730 days (2 years) by configuring the retention setting on the Log Analytics workspace. The default is 90 days. Retention beyond 90 days incurs additional costs. For longer retention, use diagnostic settings to export data to a storage account.

</details>
```

### Step 6.5: Write `07-observability/02-logs-metrics-analysis/hands-on-lab.md`

- [ ] Write `07-observability/02-logs-metrics-analysis/hands-on-lab.md` with the following content:

```markdown
# Hands-On Lab --- Logs, Metrics, and Analysis

## Prerequisites

- An active Azure subscription
- Azure CLI installed and configured (`az login`)
- Application Insights resource with data (use the resource from the OpenTelemetry lab, or any app sending telemetry)

### Initial Setup

```bash
RESOURCE_GROUP="ai200-monitoring-lab"
LOCATION="eastus"
AI_NAME="ai200-monitoring-insights"

az group create --name $RESOURCE_GROUP --location $LOCATION

# Create Application Insights resource
az monitor app-insights component create \
  --app $AI_NAME --location $LOCATION \
  --resource-group $RESOURCE_GROUP --application-type web
```

---

## Lab 1: KQL Queries in Application Insights

### Objective

Write KQL queries to analyze request performance, detect errors, and correlate telemetry across tables.

### Step 1.1: Basic Request Analysis

Navigate to Application Insights > Logs in the Azure portal, or use the CLI:

```bash
# Top 10 slowest requests in the last hour
az monitor app-insights query --app $AI_NAME --resource-group $RESOURCE_GROUP \
  --analytics-query "
    requests
    | where timestamp > ago(1h)
    | top 10 by duration desc
    | project timestamp, name, duration, resultCode"
```

### Step 1.2: Error Rate Over Time

```bash
az monitor app-insights query --app $AI_NAME --resource-group $RESOURCE_GROUP \
  --analytics-query "
    requests
    | where timestamp > ago(24h)
    | summarize
        total = count(),
        errors = countif(resultCode startswith '5'),
        errorRate = round(100.0 * countif(resultCode startswith '5') / count(), 2)
      by bin(timestamp, 1h)
    | order by timestamp asc"
```

### Step 1.3: Join Requests with Exceptions

```bash
az monitor app-insights query --app $AI_NAME --resource-group $RESOURCE_GROUP \
  --analytics-query "
    requests
    | where resultCode startswith '5'
    | join kind=inner (
        exceptions
        | project operation_Id, exceptionType = type, exceptionMessage = outerMessage
      ) on operation_Id
    | project timestamp, url = name, resultCode, exceptionType, exceptionMessage
    | take 20"
```

### Step 1.4: Parse Custom Dimensions

```bash
az monitor app-insights query --app $AI_NAME --resource-group $RESOURCE_GROUP \
  --analytics-query "
    traces
    | where timestamp > ago(1h)
    | extend parsed = todynamic(customDimensions)
    | extend category = tostring(parsed.Category)
    | where isnotempty(category)
    | summarize count() by category
    | order by count_ desc"
```

---

## Lab 2: Create Alert Rules and Action Groups

### Objective

Create an action group and configure metric and log alert rules.

### Step 2.1: Create an Action Group

```bash
az monitor action-group create \
  --name "OpsAlerts" \
  --resource-group $RESOURCE_GROUP \
  --short-name "Ops" \
  --action email ops-email ops@example.com
```

**Expected output (truncated):**
```json
{
  "name": "OpsAlerts",
  "enabled": true,
  "emailReceivers": [
    { "name": "ops-email", "emailAddress": "ops@example.com", "status": "Enabled" }
  ]
}
```

### Step 2.2: Create a Log Alert for High Exception Rate

```bash
AI_RESOURCE_ID=$(az monitor app-insights component show \
  --app $AI_NAME --resource-group $RESOURCE_GROUP --query id -o tsv)

AG_ID=$(az monitor action-group show \
  --name OpsAlerts --resource-group $RESOURCE_GROUP --query id -o tsv)

az monitor scheduled-query create \
  --name "HighExceptionRate" \
  --resource-group $RESOURCE_GROUP \
  --scopes $AI_RESOURCE_ID \
  --condition "count > 5" \
  --condition-query "exceptions | where timestamp > ago(5m) | summarize count()" \
  --window-size 5 \
  --evaluation-frequency 5 \
  --severity 2 \
  --action $AG_ID
```

### Step 2.3: Verify the Alert Rule

```bash
az monitor scheduled-query list --resource-group $RESOURCE_GROUP --output table
```

**Expected output:**
```
Name                 Severity  WindowSize  Frequency  Enabled
-------------------  --------  ----------  ---------  -------
HighExceptionRate    2         5           5          true
```

---

## Cleanup

```bash
az group delete --name $RESOURCE_GROUP --yes --no-wait
echo "Cleanup initiated."
```

---

## Lab Summary

| Lab | Key Skills Practiced |
|-----|---------------------|
| Lab 1 | KQL queries: filtering, aggregation, joins, dynamic column parsing |
| Lab 2 | Action group creation, log alert rules, alert verification |
```

### Step 6.6: Write `07-observability/02-logs-metrics-analysis/code-examples/KqlQueries.kql`

- [ ] Create directory `07-observability/02-logs-metrics-analysis/code-examples/` if it does not exist and write `KqlQueries.kql`:

```kql
// KqlQueries.kql
// Common KQL query patterns for Application Insights analysis

// ===== ERROR ANALYSIS =====

// Error rate over time (5-minute buckets)
requests
| where timestamp > ago(24h)
| summarize
    total = count(),
    errors = countif(resultCode startswith "5"),
    errorRate = round(100.0 * countif(resultCode startswith "5") / count(), 2)
  by bin(timestamp, 5m)
| render timechart

// Top exceptions by type
exceptions
| where timestamp > ago(24h)
| summarize count() by type, outerMessage
| top 10 by count_
| render barchart

// Exceptions correlated with requests
requests
| where resultCode startswith "5"
| join kind=inner (
    exceptions
    | project operation_Id, exceptionType = type, message = outerMessage
  ) on operation_Id
| summarize exceptionCount = count() by name, exceptionType
| order by exceptionCount desc


// ===== PERFORMANCE ANALYSIS =====

// Slow endpoints (p95 > 2 seconds)
requests
| where timestamp > ago(1h)
| summarize
    avgDuration = avg(duration),
    p95Duration = percentile(duration, 95),
    requestCount = count()
  by name
| where p95Duration > 2000
| order by p95Duration desc

// Dependency performance breakdown
dependencies
| where timestamp > ago(1h)
| summarize
    avgDuration = avg(duration),
    p95Duration = percentile(duration, 95),
    failureRate = round(100.0 * countif(success == false) / count(), 2),
    callCount = count()
  by target, type
| order by p95Duration desc


// ===== DISTRIBUTED TRACING =====

// End-to-end trace for a specific operation
let traceId = "INSERT_OPERATION_ID_HERE";
union requests, dependencies, exceptions, traces
| where operation_Id == traceId
| project timestamp, itemType, name, duration, resultCode, message
| order by timestamp asc

// Service dependency map (which services call which)
dependencies
| where timestamp > ago(1h)
| summarize callCount = count(), avgDuration = avg(duration) by cloud_RoleName, target
| order by callCount desc


// ===== CUSTOM DIMENSIONS =====

// Parse JSON custom dimensions
traces
| where timestamp > ago(1h)
| extend parsed = todynamic(customDimensions)
| extend userId = tostring(parsed.UserId)
| extend orderId = tostring(parsed.OrderId)
| where isnotempty(orderId)
| project timestamp, message, userId, orderId

// mv-expand array properties
customEvents
| where timestamp > ago(24h)
| extend tags = todynamic(customDimensions).Tags
| where isnotempty(tags)
| mv-expand tag = tags
| summarize count() by tostring(tag)
| top 20 by count_


// ===== WORKBOOK QUERIES (with parameters) =====

// Request overview (use with TimeRange and Endpoint parameters)
// Replace {TimeRange:start}, {TimeRange:end}, {Endpoint} with actual values when running standalone
requests
| where timestamp > ago(24h)  // Replace with: between ({TimeRange:start} .. {TimeRange:end})
| summarize
    requests = count(),
    failures = countif(resultCode startswith "5"),
    avgDuration = round(avg(duration), 0),
    p95Duration = round(percentile(duration, 95), 0)
  by bin(timestamp, 1h)  // Replace with: bin(timestamp, {TimeRange:grain})
| render timechart


// ===== AVAILABILITY AND HEALTH =====

// Service health summary by role
requests
| where timestamp > ago(1h)
| summarize
    totalRequests = count(),
    errorRate = round(100.0 * countif(resultCode startswith "5") / count(), 2),
    avgDuration = round(avg(duration), 0)
  by cloud_RoleName
| extend status = case(
    errorRate > 5, "Critical",
    errorRate > 1, "Warning",
    "Healthy")
```

### Step 6.7: Commit Logs/Metrics/Analysis reshape

- [ ] Stage and commit all files in `07-observability/02-logs-metrics-analysis/`:
  ```
  git add 07-observability/02-logs-metrics-analysis/
  git commit -m "Reshape logs/metrics content for KQL and Workbooks focus (AI-200 chunk 4)"
  ```

---

## Task 7: Final Verification

### Step 7.1: Verify all files exist

- [ ] Run a directory listing to confirm all expected files are in place:
  ```bash
  echo "=== Cosmos DB AI ===" && ls -la 02-cosmos-db/01-cosmos-nosql-ai/
  echo "=== Service Bus ===" && ls -la 05-backend-services/01-service-bus/
  echo "=== Event Grid ===" && ls -la 05-backend-services/02-event-grid/
  echo "=== Azure Functions ===" && ls -la 05-backend-services/03-azure-functions/
  echo "=== OpenTelemetry ===" && ls -la 07-observability/01-opentelemetry/
  echo "=== Logs/Metrics ===" && ls -la 07-observability/02-logs-metrics-analysis/
  ```

### Step 7.2: Verify file sizes are within range

- [ ] Check that notes.md files are between 300-500 lines, cheat-sheets are 150-250 lines, and practice questions have 8-10 questions each:
  ```bash
  wc -l 02-cosmos-db/01-cosmos-nosql-ai/notes.md
  wc -l 07-observability/01-opentelemetry/notes.md
  wc -l 07-observability/02-logs-metrics-analysis/notes.md
  ```

### Step 7.3: Final summary commit (if needed)

- [ ] If any adjustments were made during verification, create a final cleanup commit:
  ```
  git add -A
  git commit -m "Chunk 4 verification and cleanup (AI-200 migration)"
  ```
