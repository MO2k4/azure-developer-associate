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
