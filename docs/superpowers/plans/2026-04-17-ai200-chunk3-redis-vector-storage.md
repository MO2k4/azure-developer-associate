# AI-200 Chunk 3 — Redis Vector Storage

Overview

Plan for Redis-based vector storage and RediSearch usage: vector index storage, float32 binary format, dimension limits (up to 32768), and RediSearch/Redis Stack requirements.

Goal

- Teach how to store and query vectors in Redis, choose index parameters, and understand platform limitations (Enterprise/Flash notes where relevant).

Planned deliverables (5-file treatment)

- README.md
- notes.md (vector binary storage, metric conventions, dimension limits)
- cheat-sheet.md (RediSearch index creation and query snippets)
- practice-questions.md
- hands-on-lab.md
- code-examples/redis_vector_storage.py

Checklist

- [ ] README.md
- [ ] notes.md covering float32 layout and RediSearch vector storage specifics
- [ ] cheat-sheet.md with RediSearch commands and index hints
- [ ] practice-questions.md
- [ ] hands-on-lab.md with experiments on recall vs resources
- [ ] Add code-examples/redis_vector_storage.py

Notes & gotchas

- Document Enterprise vs OSS limitations, vector metric choices, and storage formats (float32 bytes)

## Task Block 6: Redis Vector Storage (Python)

### Step 6.1 — Write `04-azure-managed-redis/03-redis-vector-storage/README.md`

- [ ] Replace the placeholder README at `04-azure-managed-redis/03-redis-vector-storage/README.md`

```markdown
# Redis Vector Storage

## Learning Path 4: Azure Managed Redis

### Overview

This module covers Redis as a vector database using the RediSearch module for vector similarity search. You must understand HNSW and FLAT index types in Redis, how to create vector indexes, perform similarity queries with hybrid filtering, and integrate with Python using redis-py.

### Learning Objectives

After completing this module, you should be able to:

- Configure Redis Enterprise for vector search with RediSearch
- Create FLAT and HNSW vector indexes
- Store embeddings as Redis hashes with vector fields
- Perform KNN and range-based similarity queries
- Combine vector search with tag, numeric, and text filters
- Use redis-py for vector operations in Python

### Exam Relevance

This topic falls under **"Implement vector search solutions"** within the AI-200 data tier. Expect 2-3 questions covering:

- Redis Enterprise tier requirement for RediSearch
- FLAT vs HNSW index type selection
- Vector query syntax (`KNN`, `VECTOR_RANGE`)
- Hybrid filtering with vector search
- Comparison with pgvector for vector storage

### Microsoft Learn Resources

| Resource | Link |
|----------|------|
| Vector search in Azure Cache for Redis | https://learn.microsoft.com/en-us/azure/azure-cache-for-redis/cache-tutorial-vector-similarity |
| RediSearch vector similarity | https://redis.io/docs/interact/search-and-query/search/vectors/ |
| redis-py vector search | https://redis.readthedocs.io/en/stable/examples/search_vector_similarity_examples.html |

### Study Materials in This Module

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes for Redis vector storage |
| [cheat-sheet.md](cheat-sheet.md) | Index creation, query syntax, filter patterns |
| [practice-questions.md](practice-questions.md) | 10 exam-style practice questions with explanations |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step labs: create indexes, store/query vectors |
| [code-examples/](code-examples/) | Python redis-py vector search examples |
```

### Step 6.2 — Write `04-azure-managed-redis/03-redis-vector-storage/notes.md`

- [ ] Create `04-azure-managed-redis/03-redis-vector-storage/notes.md`

```markdown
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
```

### Step 6.3 — Write `04-azure-managed-redis/03-redis-vector-storage/cheat-sheet.md`

- [ ] Create `04-azure-managed-redis/03-redis-vector-storage/cheat-sheet.md`

```markdown
# Cheat Sheet - Redis Vector Storage

## Index Creation

```bash
# HNSW index (approximate, fast queries)
FT.CREATE idx:docs ON HASH PREFIX 1 doc:
  SCHEMA
    title TEXT
    category TAG
    created_at NUMERIC SORTABLE
    embedding VECTOR HNSW 6
      TYPE FLOAT32 DIM 1536 DISTANCE_METRIC COSINE

# FLAT index (exact, brute-force)
FT.CREATE idx:docs_flat ON HASH PREFIX 1 doc:
  SCHEMA
    title TEXT
    embedding VECTOR FLAT 6
      TYPE FLOAT32 DIM 1536 DISTANCE_METRIC COSINE

# HNSW with custom params
FT.CREATE idx:docs_tuned ON HASH PREFIX 1 doc:
  SCHEMA
    embedding VECTOR HNSW 12
      TYPE FLOAT32 DIM 1536 DISTANCE_METRIC COSINE
      M 24 EF_CONSTRUCTION 200 EF_RUNTIME 100

# Drop index (keep documents)
FT.DROPINDEX idx:docs

# Index info
FT.INFO idx:docs
```

## Storing Vectors

```bash
# Store as hash with binary vector data
HSET doc:1 title "Doc Title" category "ai" embedding "\x00\x00..."
```

```python
# Python: store with numpy
import numpy as np
embedding = np.array([0.1, 0.2, ...], dtype=np.float32)
r.hset("doc:1", mapping={
    "title": "Doc Title",
    "category": "ai",
    "embedding": embedding.tobytes(),
})
```

## Query Syntax

### KNN Queries

```bash
# Basic KNN (all docs)
FT.SEARCH idx:docs "*=>[KNN 5 @embedding $vec AS dist]"
  PARAMS 2 vec "\x00..." SORTBY dist DIALECT 2

# KNN with tag filter
FT.SEARCH idx:docs "(@category:{ai})=>[KNN 5 @embedding $vec AS dist]"
  PARAMS 2 vec "\x00..." SORTBY dist DIALECT 2

# KNN with numeric filter
FT.SEARCH idx:docs "(@created_at:[1700000000 +inf])=>[KNN 5 @embedding $vec AS dist]"
  PARAMS 2 vec "\x00..." SORTBY dist DIALECT 2

# KNN with text filter
FT.SEARCH idx:docs "(@title:vector search)=>[KNN 5 @embedding $vec AS dist]"
  PARAMS 2 vec "\x00..." SORTBY dist DIALECT 2

# Combined filters
FT.SEARCH idx:docs "(@category:{ai} @created_at:[1700000000 +inf])=>[KNN 10 @embedding $vec AS dist]"
  PARAMS 2 vec "\x00..." SORTBY dist DIALECT 2
```

### Range Queries

```bash
# All docs within distance 0.3
FT.SEARCH idx:docs "@embedding:[VECTOR_RANGE 0.3 $vec]"
  PARAMS 2 vec "\x00..." SORTBY __embedding_score DIALECT 2
```

## Python redis-py Snippets

```python
# pip install redis numpy

import redis
import numpy as np
from redis.commands.search.field import TextField, TagField, NumericField, VectorField
from redis.commands.search.indexDefinition import IndexDefinition, IndexType
from redis.commands.search.query import Query

# Connect
r = redis.Redis(host="...", port=6380, password="...", ssl=True)

# Create index
schema = (
    TextField("title"),
    TagField("category"),
    NumericField("created_at", sortable=True),
    VectorField("embedding", "HNSW", {
        "TYPE": "FLOAT32", "DIM": 1536, "DISTANCE_METRIC": "COSINE"
    }),
)
defn = IndexDefinition(prefix=["doc:"], index_type=IndexType.HASH)
r.ft("idx").create_index(schema, definition=defn)

# Store
emb = np.random.rand(1536).astype(np.float32)
r.hset("doc:1", mapping={"title": "Test", "category": "ai", "embedding": emb.tobytes()})

# KNN search
q = (Query("*=>[KNN 5 @embedding $vec AS dist]")
     .sort_by("dist").return_fields("title", "dist").dialect(2))
results = r.ft("idx").search(q, query_params={"vec": emb.tobytes()})

# Filtered search
q = (Query("(@category:{ai})=>[KNN 5 @embedding $vec AS dist]")
     .sort_by("dist").return_fields("title", "dist").dialect(2))
results = r.ft("idx").search(q, query_params={"vec": emb.tobytes()})

# Range search
q = (Query("@embedding:[VECTOR_RANGE 0.3 $vec]")
     .sort_by("__embedding_score").return_fields("title").dialect(2))
results = r.ft("idx").search(q, query_params={"vec": emb.tobytes()})
```

---

## FLAT vs HNSW Quick Reference

| | FLAT | HNSW |
|--|------|------|
| Recall | 100% | ~95-99% |
| Speed | O(n) | O(log n) |
| Memory | Low | Higher |
| Best for | < 100K vectors | > 100K vectors |
| Exact results? | Yes | No (approximate) |

## Distance Metrics

| Metric | Range | Most Similar | Use Case |
|--------|-------|-------------|----------|
| COSINE | 0-2 | 0 | Text embeddings |
| L2 | 0-inf | 0 | Image embeddings |
| IP | -inf to inf | Most negative | Normalized vectors |

---

## Common Exam Gotchas

1. **Enterprise tier required** for RediSearch and vector search. Premium does NOT support it.
2. **Vectors are stored as raw bytes** (FLOAT32), not JSON arrays or strings.
3. **COSINE returns distance (0-2)**, not similarity (0-1). Lower = more similar.
4. **Pre-filter syntax**: filter BEFORE `=>[KNN ...]`, not after.
5. **`*` matches all documents** — use as the filter for unfiltered KNN.
6. **DIALECT 2 is required** for vector search queries.
7. **FLAT gives 100% recall** but is O(n). HNSW is approximate but O(log n).
8. **Max dimensions is 32,768** in Redis, vs 2,000 in pgvector.
9. **Vectors are immediately searchable** after insertion — no index rebuild needed.
10. **EF_RUNTIME controls query recall** (higher = better recall, slower query).
```

### Step 6.4 — Write `04-azure-managed-redis/03-redis-vector-storage/practice-questions.md`

- [ ] Create `04-azure-managed-redis/03-redis-vector-storage/practice-questions.md`

```markdown
# Practice Questions - Redis Vector Storage

## Question 1 - Tier Requirement

You want to use Redis as a vector database for similarity search in your Azure application. Which Azure Cache for Redis tier must you use?

- A) Standard
- B) Premium
- C) Enterprise or Enterprise Flash
- D) Any tier with the vector module enabled

<details>
<summary>Answer</summary>

**C) Enterprise or Enterprise Flash**

Vector search in Redis requires the RediSearch module, which is only available in the Enterprise and Enterprise Flash tiers. Standard and Premium tiers do not include RediSearch. There is no way to enable the vector module on lower tiers.

</details>

---

## Question 2 - Index Type Selection

Your application stores 50,000 product embeddings and requires 100% accurate similarity search results for compliance reasons. Which Redis vector index type should you use?

- A) HNSW
- B) FLAT
- C) IVFFlat
- D) B-tree

<details>
<summary>Answer</summary>

**B) FLAT**

FLAT index performs exact brute-force search, guaranteeing 100% recall. For 50,000 vectors, FLAT is still performant (O(n) with n=50K is manageable). HNSW provides approximate results with less than 100% recall. IVFFlat is a pgvector index type, not available in Redis. B-tree indexes do not support vector similarity search.

</details>

---

## Question 3 - Vector Storage Format

You are storing embeddings in Redis hashes. Your Python code generates a list of 1536 floating-point numbers. How should you store the embedding in the Redis hash?

- A) As a JSON string: `json.dumps(embedding)`
- B) As a comma-separated string: `",".join(str(x) for x in embedding)`
- C) As raw bytes: `np.array(embedding, dtype=np.float32).tobytes()`
- D) As a Python pickle: `pickle.dumps(embedding)`

<details>
<summary>Answer</summary>

**C) As raw bytes: `np.array(embedding, dtype=np.float32).tobytes()`**

Redis RediSearch expects vector data in raw binary format (FLOAT32 or FLOAT64). Converting to a numpy array with dtype=float32 and calling .tobytes() produces the correct binary representation. JSON strings, comma-separated strings, and pickle formats are not recognized by the RediSearch vector index.

</details>

---

## Question 4 - Query Syntax

You want to find the 10 most similar documents to a query vector, but only among documents tagged as "database". Which query pattern is correct?

- A) `"*=>[KNN 10 @embedding $vec AS dist]" WHERE category = "database"`
- B) `"(@category:{database})=>[KNN 10 @embedding $vec AS dist]"`
- C) `"*=>[KNN 10 @embedding $vec AS dist WHERE @category:{database}]"`
- D) `"*=>[KNN 10 @embedding $vec AS dist]" FILTER category database`

<details>
<summary>Answer</summary>

**B) `"(@category:{database})=>[KNN 10 @embedding $vec AS dist]"`**

Redis vector search uses a pre-filter syntax where the filter expression precedes `=>`. Tag filters use the `@field:{value}` syntax. Options A, C, and D use invalid syntax. The filter is applied before the KNN search, reducing the candidate set.

</details>

---

## Question 5 - HNSW Parameters

You increase `EF_RUNTIME` from 10 to 200 on your HNSW index. What is the effect?

- A) The index is rebuilt with more connections
- B) Query recall improves but query latency increases
- C) Index memory usage increases significantly
- D) Insert performance decreases

<details>
<summary>Answer</summary>

**B) Query recall improves but query latency increases**

`EF_RUNTIME` controls the size of the dynamic candidate list during query execution. A larger value explores more candidates, improving recall at the cost of higher latency. It does not affect the index structure (that is controlled by `M` and `EF_CONSTRUCTION`), memory usage, or insert performance. It is a query-time parameter.

</details>

---

## Question 6 - Distance Metric Result

You run a cosine distance vector search and get a result with distance 0.15. What does this value represent?

- A) The cosine similarity is 0.15 (15% similar)
- B) The cosine distance is 0.15 (the cosine similarity is 0.85)
- C) The L2 distance is 0.15
- D) The result is 15% of the maximum distance

<details>
<summary>Answer</summary>

**B) The cosine distance is 0.15 (the cosine similarity is 0.85)**

Redis returns cosine distance, which equals 1 - cosine similarity. A distance of 0.15 means the cosine similarity is 1 - 0.15 = 0.85, indicating high similarity. Lower distance values indicate more similar vectors. A distance of 0 means identical direction.

</details>

---

## Question 7 - Redis vs pgvector

Your application needs vector search with full ACID transactions, complex JOINs between vector results and relational tables, and does not require sub-millisecond latency. Which vector store should you choose?

- A) Redis with RediSearch
- B) PostgreSQL with pgvector
- C) Azure AI Search
- D) Cosmos DB with vector indexing

<details>
<summary>Answer</summary>

**B) PostgreSQL with pgvector**

pgvector provides full ACID transactions, standard SQL JOINs, and keeps vectors alongside relational data. Redis lacks full transaction support and relational capabilities. The question states sub-millisecond latency is not required, which is Redis's primary advantage. Azure AI Search and Cosmos DB would work but add unnecessary complexity when the requirement is relational + vector integration.

</details>

---

## Question 8 - Vector Range Query

You want to find ALL documents within a cosine distance of 0.2 from a query vector, without specifying a fixed number of results. Which query type should you use?

- A) `*=>[KNN 1000 @embedding $vec AS dist]` with a distance filter
- B) `@embedding:[VECTOR_RANGE 0.2 $vec]`
- C) `*=>[KNN * @embedding $vec AS dist]`
- D) Range queries are not supported in Redis vector search

<details>
<summary>Answer</summary>

**B) `@embedding:[VECTOR_RANGE 0.2 $vec]`**

`VECTOR_RANGE` returns all documents within the specified distance threshold, regardless of count. This is different from KNN, which returns a fixed number of results. Option A uses KNN with an arbitrarily high k, which is inefficient. Option C is invalid syntax. Range queries are fully supported in Redis vector search.

</details>

---

## Question 9 - Immediate Searchability

You add a new document with a vector embedding to a Redis hash. When can this vector be found by similarity search queries?

- A) After running `FT.REINDEX`
- B) After the next index refresh cycle (every 30 seconds)
- C) Immediately — the vector is searchable as soon as it is stored
- D) After running `BGSAVE` to persist the data

<details>
<summary>Answer</summary>

**C) Immediately — the vector is searchable as soon as it is stored**

Redis RediSearch indexes documents in real-time. When a hash matching the index prefix is created or updated, the index is updated automatically. There is no reindex command or refresh cycle needed. This is a key advantage of Redis for real-time vector search workloads. BGSAVE is for persistence, not indexing.

</details>

---

## Question 10 - Maximum Dimensions

Your embedding model outputs 3072-dimensional vectors. Can you store and index these in both Redis and pgvector?

- A) Yes in both — Redis supports up to 32,768 and pgvector supports up to 2,000 dimensions
- B) Yes in Redis (32,768 max), but NOT in pgvector (2,000 max) without dimension reduction
- C) Yes in pgvector, but NOT in Redis
- D) Neither supports 3072 dimensions

<details>
<summary>Answer</summary>

**B) Yes in Redis (32,768 max), but NOT in pgvector (2,000 max) without dimension reduction**

Redis supports vectors up to 32,768 dimensions. pgvector has a maximum of 2,000 dimensions. For 3072-dimensional vectors (e.g., text-embedding-3-large at default dimensions), you would need to use reduced dimensions in pgvector (e.g., set `dimensions=1536` in the API call) or use Redis. Alternatively, use text-embedding-3-large with the dimensions parameter to output 2,000 or fewer dimensions.

</details>
```

### Step 6.5 — Write `04-azure-managed-redis/03-redis-vector-storage/hands-on-lab.md`

- [ ] Create `04-azure-managed-redis/03-redis-vector-storage/hands-on-lab.md`

```markdown
# Hands-On Labs - Redis Vector Storage

## Prerequisites

- Azure Cache for Redis Enterprise tier (required for RediSearch)
- Python 3.10+ with pip
- Azure OpenAI resource with a `text-embedding-3-small` deployment

> **Note:** Vector search requires the Enterprise or Enterprise Flash tier. If you only have a Standard/Premium tier from the previous labs, you will need to create an Enterprise instance for this lab.

### Initial Setup

```bash
# Set variables
RESOURCE_GROUP="ai200-redis-lab"
LOCATION="eastus"
REDIS_ENTERPRISE_NAME="ai200redisvec$RANDOM"

# Create Enterprise tier Redis (if not already created)
az redisenterprise create \
  --resource-group $RESOURCE_GROUP \
  --name $REDIS_ENTERPRISE_NAME \
  --location $LOCATION \
  --sku Balanced_B5 \
  --module-name RediSearch

# Get connection details
REDIS_HOST=$(az redisenterprise database show \
  --resource-group $RESOURCE_GROUP \
  --cluster-name $REDIS_ENTERPRISE_NAME \
  --database-name default \
  --query hostName --output tsv)
REDIS_KEY=$(az redisenterprise database list-keys \
  --resource-group $RESOURCE_GROUP \
  --cluster-name $REDIS_ENTERPRISE_NAME \
  --database-name default \
  --query primaryKey --output tsv)

# Install Python packages
pip install redis numpy openai
```

---

## Lab 1: Create a Vector Index

### Objective

Create a Redis vector index and verify it is ready to accept documents.

### Step 1.1: Create the Index

Create a file named `setup_index.py`:

```python
import redis
import os

r = redis.Redis(
    host=os.environ["REDIS_HOST"],
    port=10000,
    password=os.environ["REDIS_KEY"],
    ssl=True,
)

# Test connection
print(f"Connected: {r.ping()}")

# Drop existing index if present
try:
    r.ft("idx:docs").dropindex(delete_documents=False)
    print("Dropped existing index.")
except:
    pass

# Create HNSW vector index
from redis.commands.search.field import TextField, TagField, NumericField, VectorField
from redis.commands.search.indexDefinition import IndexDefinition, IndexType

schema = (
    TextField("title", weight=1.0),
    TextField("content", weight=1.0),
    TagField("category", separator=","),
    NumericField("created_at", sortable=True),
    VectorField("embedding", "HNSW", {
        "TYPE": "FLOAT32",
        "DIM": 1536,
        "DISTANCE_METRIC": "COSINE",
        "M": 16,
        "EF_CONSTRUCTION": 200,
    }),
)

definition = IndexDefinition(prefix=["doc:"], index_type=IndexType.HASH)
r.ft("idx:docs").create_index(schema, definition=definition)
print("Index 'idx:docs' created successfully.")

# Verify
info = r.ft("idx:docs").info()
print(f"Index name: {info['index_name']}")
print(f"Num docs: {info['num_docs']}")
```

Run it:

```bash
export REDIS_HOST="your-enterprise-redis.redis.cache.windows.net"
export REDIS_KEY="your-access-key"
python setup_index.py
```

**Expected output:**
```
Connected: True
Index 'idx:docs' created successfully.
Index name: idx:docs
Num docs: 0
```

---

## Lab 2: Store and Search Vectors

### Objective

Generate embeddings, store them in Redis, and perform similarity searches.

### Step 2.1: Store Documents with Embeddings

Create a file named `store_and_search.py`:

```python
import os
import time
import numpy as np
import redis
from openai import AzureOpenAI
from redis.commands.search.query import Query

# Connections
r = redis.Redis(
    host=os.environ["REDIS_HOST"], port=10000,
    password=os.environ["REDIS_KEY"], ssl=True)

openai_client = AzureOpenAI(
    azure_endpoint=os.environ["AZURE_OPENAI_ENDPOINT"],
    api_key=os.environ["AZURE_OPENAI_API_KEY"],
    api_version="2024-02-01",
)

# Sample documents
documents = [
    {"title": "Azure AI Search", "content": "Cloud search service with built-in AI enrichment capabilities", "category": "search"},
    {"title": "PostgreSQL pgvector", "content": "Open-source extension for vector similarity search in PostgreSQL", "category": "database"},
    {"title": "Azure OpenAI Service", "content": "REST API access to GPT-4 and embedding models on Azure", "category": "ai"},
    {"title": "Redis Vector Search", "content": "In-memory vector similarity search using RediSearch module", "category": "database"},
    {"title": "Cosmos DB", "content": "Globally distributed NoSQL database with vector indexing support", "category": "database"},
    {"title": "Azure Machine Learning", "content": "Cloud service for training and deploying machine learning models", "category": "ai"},
    {"title": "RAG Architecture", "content": "Retrieval-augmented generation combining search with LLM generation", "category": "architecture"},
    {"title": "HNSW Algorithm", "content": "Hierarchical navigable small world graph for approximate nearest neighbor", "category": "algorithm"},
]

# Generate embeddings
print("Generating embeddings...")
texts = [d["content"] for d in documents]
response = openai_client.embeddings.create(input=texts, model="text-embedding-3-small")
embeddings = [np.array(item.embedding, dtype=np.float32) for item in response.data]

# Store in Redis
print("Storing documents...")
pipe = r.pipeline()
for i, doc in enumerate(documents):
    pipe.hset(f"doc:{i}", mapping={
        "title": doc["title"],
        "content": doc["content"],
        "category": doc["category"],
        "created_at": int(time.time()),
        "embedding": embeddings[i].tobytes(),
    })
pipe.execute()
print(f"Stored {len(documents)} documents.")

# === KNN Search ===
print("\n=== KNN Search: 'vector database for AI applications' ===")
query_text = "vector database for AI applications"
query_resp = openai_client.embeddings.create(input=query_text, model="text-embedding-3-small")
query_emb = np.array(query_resp.data[0].embedding, dtype=np.float32)

q = (Query("*=>[KNN 5 @embedding $vec AS distance]")
     .sort_by("distance")
     .return_fields("title", "category", "distance")
     .dialect(2))

results = r.ft("idx:docs").search(q, query_params={"vec": query_emb.tobytes()})
for doc in results.docs:
    print(f"  {doc.title} [{doc.category}] — distance: {doc.distance}")

# === Filtered Search ===
print("\n=== Filtered Search: category 'database' only ===")
q = (Query("(@category:{database})=>[KNN 5 @embedding $vec AS distance]")
     .sort_by("distance")
     .return_fields("title", "category", "distance")
     .dialect(2))

results = r.ft("idx:docs").search(q, query_params={"vec": query_emb.tobytes()})
for doc in results.docs:
    print(f"  {doc.title} [{doc.category}] — distance: {doc.distance}")

# === Range Search ===
print("\n=== Range Search: distance < 0.4 ===")
q = (Query("@embedding:[VECTOR_RANGE 0.4 $vec]")
     .sort_by("__embedding_score")
     .return_fields("title", "__embedding_score")
     .dialect(2))

results = r.ft("idx:docs").search(q, query_params={"vec": query_emb.tobytes()})
print(f"  Found {results.total} documents within range:")
for doc in results.docs:
    print(f"  {doc.title} — score: {doc.__embedding_score}")
```

Run it:

```bash
export AZURE_OPENAI_ENDPOINT="https://your-openai.openai.azure.com/"
export AZURE_OPENAI_API_KEY="your-api-key"
python store_and_search.py
```

**Expected output:**
```
Generating embeddings...
Storing documents...
Stored 8 documents.

=== KNN Search: 'vector database for AI applications' ===
  Redis Vector Search [database] — distance: 0.1456
  PostgreSQL pgvector [database] — distance: 0.1678
  Cosmos DB [database] — distance: 0.1892
  Azure AI Search [search] — distance: 0.2134
  HNSW Algorithm [algorithm] — distance: 0.2367

=== Filtered Search: category 'database' only ===
  Redis Vector Search [database] — distance: 0.1456
  PostgreSQL pgvector [database] — distance: 0.1678
  Cosmos DB [database] — distance: 0.1892

=== Range Search: distance < 0.4 ===
  Found 6 documents within range:
  Redis Vector Search — score: 0.1456
  PostgreSQL pgvector — score: 0.1678
  Cosmos DB — score: 0.1892
  Azure AI Search — score: 0.2134
  HNSW Algorithm — score: 0.2367
  Azure OpenAI Service — score: 0.3456
```

---

## Cleanup

```bash
# Delete the resource group if done with all labs
az group delete --name $RESOURCE_GROUP --yes --no-wait
echo "Cleanup initiated."
```

---

## Lab Summary

| Lab | Key Skills Practiced |
|-----|---------------------|
| Lab 1 | Redis Enterprise index creation, VectorField configuration, index verification |
| Lab 2 | Embedding storage as binary, KNN search, filtered search, range queries |
```

### Step 6.6 — Create `04-azure-managed-redis/03-redis-vector-storage/code-examples/redis_vector_search.py`

- [ ] Create `04-azure-managed-redis/03-redis-vector-storage/code-examples/redis_vector_search.py`

```python
# =============================================================================
# Redis Vector Storage - Python Examples
# pip install: redis numpy openai
# =============================================================================

import os
import time
import numpy as np
import redis
from redis.commands.search.field import (
    TextField, TagField, NumericField, VectorField,
)
from redis.commands.search.indexDefinition import IndexDefinition, IndexType
from redis.commands.search.query import Query
from openai import AzureOpenAI


# =============================================================================
# Example 1: Create Vector Index
# =============================================================================
def create_index(r: redis.Redis, index_name: str = "idx:docs"):
    """Create an HNSW vector index with hybrid search fields."""
    # Drop existing index
    try:
        r.ft(index_name).dropindex(delete_documents=False)
    except Exception:
        pass

    schema = (
        TextField("title", weight=1.0),
        TextField("content", weight=1.0),
        TagField("category", separator=","),
        NumericField("created_at", sortable=True),
        VectorField(
            "embedding",
            "HNSW",
            {
                "TYPE": "FLOAT32",
                "DIM": 1536,
                "DISTANCE_METRIC": "COSINE",
                "M": 16,
                "EF_CONSTRUCTION": 200,
            },
        ),
    )

    definition = IndexDefinition(prefix=["doc:"], index_type=IndexType.HASH)
    r.ft(index_name).create_index(schema, definition=definition)
    print(f"Index '{index_name}' created.")


# =============================================================================
# Example 2: Store Documents with Embeddings
# =============================================================================
def store_documents(
    r: redis.Redis,
    openai_client: AzureOpenAI,
    documents: list[dict],
):
    """Generate embeddings and store documents as Redis hashes."""
    # Batch generate embeddings
    texts = [d["content"] for d in documents]
    response = openai_client.embeddings.create(
        input=texts, model="text-embedding-3-small"
    )
    embeddings = [
        np.array(item.embedding, dtype=np.float32)
        for item in response.data
    ]

    # Store as Redis hashes using pipeline for efficiency
    pipe = r.pipeline()
    for i, doc in enumerate(documents):
        key = f"doc:{i}"
        pipe.hset(
            key,
            mapping={
                "title": doc["title"],
                "content": doc["content"],
                "category": doc.get("category", "general"),
                "created_at": int(time.time()),
                "embedding": embeddings[i].tobytes(),
            },
        )
    pipe.execute()
    print(f"Stored {len(documents)} documents with embeddings.")


# =============================================================================
# Example 3: KNN Vector Search
# =============================================================================
def knn_search(
    r: redis.Redis,
    openai_client: AzureOpenAI,
    query_text: str,
    k: int = 5,
    index_name: str = "idx:docs",
) -> list[dict]:
    """Find the k most similar documents to a query."""
    # Generate query embedding
    response = openai_client.embeddings.create(
        input=query_text, model="text-embedding-3-small"
    )
    query_emb = np.array(response.data[0].embedding, dtype=np.float32)

    # Build and execute query
    q = (
        Query(f"*=>[KNN {k} @embedding $vec AS distance]")
        .sort_by("distance")
        .return_fields("title", "category", "distance")
        .dialect(2)
    )

    results = r.ft(index_name).search(
        q, query_params={"vec": query_emb.tobytes()}
    )

    docs = []
    print(f"\nKNN Search: '{query_text}' (top {k})")
    for doc in results.docs:
        print(f"  {doc.title} [{doc.category}] — distance: {doc.distance}")
        docs.append(
            {"id": doc.id, "title": doc.title, "distance": float(doc.distance)}
        )
    return docs


# =============================================================================
# Example 4: Filtered Vector Search
# =============================================================================
def filtered_search(
    r: redis.Redis,
    openai_client: AzureOpenAI,
    query_text: str,
    category: str,
    k: int = 5,
    index_name: str = "idx:docs",
) -> list[dict]:
    """Vector search filtered by category tag."""
    response = openai_client.embeddings.create(
        input=query_text, model="text-embedding-3-small"
    )
    query_emb = np.array(response.data[0].embedding, dtype=np.float32)

    q = (
        Query(
            f"(@category:{{{category}}})=>[KNN {k} @embedding $vec AS distance]"
        )
        .sort_by("distance")
        .return_fields("title", "category", "distance")
        .dialect(2)
    )

    results = r.ft(index_name).search(
        q, query_params={"vec": query_emb.tobytes()}
    )

    docs = []
    print(f"\nFiltered Search: '{query_text}' in category '{category}'")
    for doc in results.docs:
        print(f"  {doc.title} [{doc.category}] — distance: {doc.distance}")
        docs.append({"id": doc.id, "title": doc.title, "distance": float(doc.distance)})
    return docs


# =============================================================================
# Example 5: Range-Based Vector Search
# =============================================================================
def range_search(
    r: redis.Redis,
    openai_client: AzureOpenAI,
    query_text: str,
    max_distance: float = 0.3,
    index_name: str = "idx:docs",
) -> list[dict]:
    """Find all documents within a distance threshold."""
    response = openai_client.embeddings.create(
        input=query_text, model="text-embedding-3-small"
    )
    query_emb = np.array(response.data[0].embedding, dtype=np.float32)

    q = (
        Query(f"@embedding:[VECTOR_RANGE {max_distance} $vec]")
        .sort_by("__embedding_score")
        .return_fields("title", "__embedding_score")
        .dialect(2)
    )

    results = r.ft(index_name).search(
        q, query_params={"vec": query_emb.tobytes()}
    )

    docs = []
    print(f"\nRange Search: '{query_text}' (max distance: {max_distance})")
    print(f"  Found {results.total} documents within range.")
    for doc in results.docs:
        score = getattr(doc, "__embedding_score", "N/A")
        print(f"  {doc.title} — score: {score}")
        docs.append({"id": doc.id, "title": doc.title})
    return docs


# =============================================================================
# Example 6: Hybrid Search (Vector + Text Filter)
# =============================================================================
def hybrid_text_vector_search(
    r: redis.Redis,
    openai_client: AzureOpenAI,
    query_text: str,
    text_filter: str,
    k: int = 5,
    index_name: str = "idx:docs",
):
    """Combine full-text filter with vector similarity."""
    response = openai_client.embeddings.create(
        input=query_text, model="text-embedding-3-small"
    )
    query_emb = np.array(response.data[0].embedding, dtype=np.float32)

    # Text filter on 'content' field + vector KNN
    q = (
        Query(
            f"(@content:{text_filter})=>[KNN {k} @embedding $vec AS distance]"
        )
        .sort_by("distance")
        .return_fields("title", "content", "distance")
        .dialect(2)
    )

    results = r.ft(index_name).search(
        q, query_params={"vec": query_emb.tobytes()}
    )

    print(f"\nHybrid Search: vector='{query_text}', text='{text_filter}'")
    for doc in results.docs:
        print(f"  {doc.title} — distance: {doc.distance}")


# =============================================================================
# Main
# =============================================================================
if __name__ == "__main__":
    # Connect to Redis Enterprise
    r = redis.Redis(
        host=os.environ.get("REDIS_HOST", "localhost"),
        port=int(os.environ.get("REDIS_PORT", "10000")),
        password=os.environ.get("REDIS_KEY", ""),
        ssl=True,
    )

    openai_client = AzureOpenAI(
        azure_endpoint=os.environ["AZURE_OPENAI_ENDPOINT"],
        api_key=os.environ["AZURE_OPENAI_API_KEY"],
        api_version="2024-02-01",
    )

    # Setup
    print("=== Setup ===")
    create_index(r)

    documents = [
        {"title": "pgvector", "content": "PostgreSQL vector extension for similarity search", "category": "database"},
        {"title": "Redis Search", "content": "In-memory vector similarity using RediSearch", "category": "database"},
        {"title": "Azure AI", "content": "AI and machine learning services on Azure cloud", "category": "ai"},
        {"title": "RAG Pipeline", "content": "Retrieval-augmented generation with vector search", "category": "architecture"},
    ]
    store_documents(r, openai_client, documents)

    # Searches
    knn_search(r, openai_client, "vector database for AI")
    filtered_search(r, openai_client, "similarity search", category="database")
    range_search(r, openai_client, "machine learning on cloud", max_distance=0.4)
    hybrid_text_vector_search(r, openai_client, "search technology", text_filter="vector")
```

### Step 6.7 — Commit Redis Vector Storage

- [ ] Stage and commit all files in `04-azure-managed-redis/03-redis-vector-storage/`:

```bash
git add 04-azure-managed-redis/03-redis-vector-storage/
git commit -m "Add Redis Vector Storage study content (AI-200 Chunk 3)

Complete 5-file treatment covering Redis vector similarity search with
RediSearch, HNSW and FLAT indexes, KNN and range queries, hybrid filtering,
and redis-py Python integration."
```