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
