# Redis Vector Storage - Study Notes

## 1. Redis as a Vector Database

### Why Redis for Vectors?

Redis with the RediSearch module provides sub-millisecond vector similarity search with the ability to combine vector queries with attribute filtering. It excels as a real-time vector cache or primary vector store for low-latency requirements.

### Key Advantages

| Advantage | Description |
|-----------|-------------|
| **Sub-millisecond latency** | In-memory storage for fastest possible vector queries |
| **Hybrid queries** | Combine vector similarity with tag, numeric, and text filters |
| **Real-time updates** | Vectors are searchable immediately after insertion |
| **Familiar Redis operations** | Use standard Redis hash operations to store and update vectors |
| **Horizontal scaling** | Redis clustering distributes vectors across shards |

### Requirements

| Requirement | Details |
|-------------|---------|
| **Redis tier** | Enterprise or Enterprise Flash (RediSearch module required) |
| **Module** | RediSearch 2.4+ |
| **Maximum dimensions** | 32,768 |
| **Vector types** | FLOAT32, FLOAT64 |

**Exam tip:** Vector search requires the Enterprise or Enterprise Flash tier of Azure Cache for Redis. Basic, Standard, and Premium tiers do NOT include the RediSearch module. This is a key tier distinction for exam questions.

---

## 2. Index Types

### FLAT Index

FLAT performs an exact brute-force search by computing the distance between the query vector and every indexed vector.

| Characteristic | Value |
|---------------|-------|
| **Recall** | 100% (exact) |
| **Speed** | O(n) — linear with dataset size |
| **Memory** | Low (no additional graph structure) |
| **Best for** | Small datasets (< 100K vectors), accuracy-critical use cases |
| **Build time** | Instant (no training) |

### HNSW Index

HNSW (Hierarchical Navigable Small World) performs approximate nearest neighbor search using a multi-layer graph.

| Characteristic | Value |
|---------------|-------|
| **Recall** | ~95-99% (configurable) |
| **Speed** | O(log n) — logarithmic with dataset size |
| **Memory** | Higher (graph structure) |
| **Best for** | Large datasets (> 100K vectors), latency-sensitive use cases |
| **Build time** | Longer (graph construction) |

### FLAT vs HNSW Decision

| Question | FLAT | HNSW |
|----------|------|------|
| Dataset < 100K vectors? | Preferred | Works |
| Need 100% recall? | Yes | No (approximate) |
| Need sub-millisecond at scale? | No | Yes |
| Memory constrained? | Preferred | Higher usage |
| Frequent inserts? | Fast | Moderate |

**Exam tip:** FLAT is the only option when exact (100%) recall is required. HNSW is the default choice for production workloads with large datasets because it provides logarithmic query time.

---

## 3. Creating Vector Indexes

### Index Creation with FT.CREATE

```bash
# Create an HNSW index on hash documents
FT.CREATE idx:documents
  ON HASH PREFIX 1 doc:
  SCHEMA
    title TEXT WEIGHT 1.0
    content TEXT WEIGHT 1.0
    category TAG SEPARATOR ","
    created_at NUMERIC SORTABLE
    embedding VECTOR HNSW 6
      TYPE FLOAT32
      DIM 1536
      DISTANCE_METRIC COSINE
```

### Index Parameters

#### HNSW Parameters

| Parameter | Description | Default | Range |
|-----------|-------------|---------|-------|
| `TYPE` | Vector element type | FLOAT32 | FLOAT32, FLOAT64 |
| `DIM` | Number of dimensions | Required | 1-32768 |
| `DISTANCE_METRIC` | Distance function | Required | COSINE, L2, IP |
| `M` | Max connections per node | 16 | 2-4096 |
| `EF_CONSTRUCTION` | Construction search depth | 200 | 1-4096 |
| `EF_RUNTIME` | Query search depth | 10 | 1-4096 |

#### FLAT Parameters

| Parameter | Description | Default |
|-----------|-------------|---------|
| `TYPE` | Vector element type | FLOAT32 |
| `DIM` | Number of dimensions | Required |
| `DISTANCE_METRIC` | Distance function | Required |
| `BLOCK_SIZE` | Block size for memory allocation | 1024 |

### Distance Metrics

| Metric | Description | Range | Most Similar |
|--------|-------------|-------|------------|
| **COSINE** | 1 - cosine similarity | 0 to 2 | 0 |
| **L2** | Euclidean distance | 0 to inf | 0 |
| **IP** | Inner product (negated) | -inf to inf | Most negative |

**Exam tip:** Redis's COSINE metric returns cosine distance (1 - cosine similarity), not cosine similarity directly. A result of 0 means identical vectors. This is the same convention as pgvector's `<=>` operator.

---

## 4. Storing Vectors

Vectors are stored in Redis hashes alongside other fields:

```bash
# Store a document with an embedding
HSET doc:1
  title "Azure AI Search"
  content "Cloud search with built-in AI"
  category "search"
  created_at 1700000000
  embedding "\x00\x00\x80?\x00\x00\x00@..."  # binary float32 data
```

In Python with redis-py:

```python
import numpy as np
import redis

r = redis.Redis(host="myredis.redis.cache.windows.net", port=6380,
                password="key", ssl=True)

# Store a vector as bytes
embedding = np.array([0.1, 0.2, 0.3, ...], dtype=np.float32)
r.hset("doc:1", mapping={
    "title": "Azure AI Search",
    "content": "Cloud search with built-in AI",
    "category": "search",
    "created_at": 1700000000,
    "embedding": embedding.tobytes(),
})
```

**Exam tip:** Redis stores vectors as raw bytes (FLOAT32 or FLOAT64), not as string representations. Use `numpy.tobytes()` in Python or `BitConverter.GetBytes()` in C# to convert vectors to the correct binary format.

---

## 5. Vector Search Queries

### KNN (K-Nearest Neighbors) Query

```bash
# Find the 5 most similar documents
FT.SEARCH idx:documents
  "*=>[KNN 5 @embedding $query_vec AS distance]"
  PARAMS 2 query_vec "\x00\x00\x80?..."
  SORTBY distance
  RETURN 3 title category distance
  DIALECT 2
```

### KNN with Pre-Filter

```bash
# Find top 5 similar documents in category "database"
FT.SEARCH idx:documents
  "(@category:{database})=>[KNN 5 @embedding $query_vec AS distance]"
  PARAMS 2 query_vec "\x00\x00\x80?..."
  SORTBY distance
  RETURN 3 title category distance
  DIALECT 2
```

### Range Query

```bash
# Find all documents within cosine distance 0.3
FT.SEARCH idx:documents
  "@embedding:[VECTOR_RANGE 0.3 $query_vec]"
  PARAMS 2 query_vec "\x00\x00\x80?..."
  RETURN 3 title category __embedding_score
  SORTBY __embedding_score
  DIALECT 2
```

### Hybrid Filter Patterns

```bash
# Vector + tag filter
"(@category:{ai|database})=>[KNN 10 @embedding $vec AS dist]"

# Vector + numeric range
"(@created_at:[1700000000 +inf])=>[KNN 10 @embedding $vec AS dist]"

# Vector + text search
"(@content:vector search)=>[KNN 10 @embedding $vec AS dist]"

# Combined filters
"(@category:{ai} @created_at:[1700000000 +inf])=>[KNN 5 @embedding $vec AS dist]"
```

**Exam tip:** Redis vector queries use a pre-filter pattern: the filter expression comes before `=>[KNN ...]`. The filter reduces the candidate set before the vector search runs, improving performance. Use `*` as the filter to search all documents.

---

## 6. Python redis-py Integration

### Setting Up

```python
# pip install redis numpy openai

import redis
import numpy as np
from redis.commands.search.field import (
    TextField, TagField, NumericField, VectorField
)
from redis.commands.search.indexDefinition import IndexDefinition, IndexType
from redis.commands.search.query import Query
```

### Creating an Index

```python
r = redis.Redis(host="...", port=6380, password="...", ssl=True)

# Define the schema
schema = (
    TextField("title", weight=1.0),
    TextField("content", weight=1.0),
    TagField("category", separator=","),
    NumericField("created_at", sortable=True),
    VectorField("embedding",
        "HNSW", {
            "TYPE": "FLOAT32",
            "DIM": 1536,
            "DISTANCE_METRIC": "COSINE",
            "M": 16,
            "EF_CONSTRUCTION": 200,
        }),
)

definition = IndexDefinition(prefix=["doc:"], index_type=IndexType.HASH)

# Create the index (drop if exists)
try:
    r.ft("idx:documents").dropindex(delete_documents=False)
except:
    pass
r.ft("idx:documents").create_index(schema, definition=definition)
```

### Storing Documents with Vectors

```python
from openai import AzureOpenAI

client = AzureOpenAI(azure_endpoint="...", api_key="...", api_version="2024-02-01")

def get_embedding(text: str) -> np.ndarray:
    response = client.embeddings.create(input=text, model="text-embedding-3-small")
    return np.array(response.data[0].embedding, dtype=np.float32)

# Store documents
documents = [
    {"title": "pgvector", "content": "PostgreSQL vector extension", "category": "database"},
    {"title": "Redis Search", "content": "Redis vector similarity", "category": "database"},
    {"title": "Azure AI", "content": "AI services on Azure", "category": "ai"},
]

pipe = r.pipeline()
for i, doc in enumerate(documents):
    embedding = get_embedding(doc["content"])
    pipe.hset(f"doc:{i}", mapping={
        **doc,
        "created_at": int(time.time()),
        "embedding": embedding.tobytes(),
    })
pipe.execute()
```

### KNN Search

```python
query_text = "vector database for AI"
query_emb = get_embedding(query_text)

q = (
    Query("*=>[KNN 5 @embedding $vec AS distance]")
    .sort_by("distance")
    .return_fields("title", "category", "distance")
    .dialect(2)
)

results = r.ft("idx:documents").search(
    q, query_params={"vec": query_emb.tobytes()})

for doc in results.docs:
    print(f"  {doc.title} [{doc.category}] — distance: {doc.distance}")
```

### Filtered Search

```python
# Filter by category
q = (
    Query("(@category:{database})=>[KNN 5 @embedding $vec AS distance]")
    .sort_by("distance")
    .return_fields("title", "category", "distance")
    .dialect(2)
)

results = r.ft("idx:documents").search(
    q, query_params={"vec": query_emb.tobytes()})
```

---

## 7. Redis vs pgvector Comparison

| Feature | Redis (RediSearch) | pgvector |
|---------|-------------------|----------|
| **Latency** | Sub-millisecond | Low milliseconds |
| **Storage** | In-memory | On-disk (with caching) |
| **Max dimensions** | 32,768 | 2,000 |
| **Index types** | FLAT, HNSW | IVFFlat, HNSW |
| **Filtering** | Tag, numeric, text + vector | Full SQL WHERE + vector |
| **Transactions** | Limited | Full ACID |
| **Cost** | Higher (memory-bound) | Lower (disk-based) |
| **Best for** | Real-time cache, low-latency queries | Unified data + vector store |
| **Tier requirement** | Enterprise/Enterprise Flash | Any Flexible Server tier |

**Exam tip:** Choose Redis for sub-millisecond latency requirements and real-time vector caching. Choose pgvector when you need vectors alongside relational data in a transactional store. They can be used together — pgvector as the persistent store, Redis as the vector cache.
