# pgvector Embeddings - Study Notes

## 1. What Are Embeddings?

### Definition

Embeddings are dense numerical vectors that represent the semantic meaning of text, images, or other data. A neural network (the embedding model) maps input data into a high-dimensional vector space where semantically similar items land close together.

| Concept | Keyword Search | Semantic Search (Embeddings) |
|---------|---------------|------------------------------|
| **Matching** | Exact token overlap | Meaning-based similarity |
| **"car" vs "automobile"** | No match | High similarity |
| **"bank" (financial) vs "bank" (river)** | Same token, no disambiguation | Different vectors depending on context |
| **Query: "how to fix a flat tire"** | Must contain "flat" and "tire" | Matches "changing a punctured wheel" |
| **Data representation** | Inverted index of terms | Float vector per document |
| **Index type** | B-tree / GIN / full-text | IVFFlat / HNSW |

### Why Embeddings Matter

- Enable **semantic search**: find documents by meaning, not just keywords
- Power **recommendation systems**: "users who liked X also liked Y" via vector proximity
- Support **RAG (Retrieval-Augmented Generation)**: retrieve relevant context for LLMs
- Allow **cross-modal search**: text query against image embeddings (CLIP models)

**Exam tip:** When a question asks about finding "semantically similar" or "conceptually related" content, the answer involves embeddings and vector search, not full-text search with `tsvector`/`tsquery`.

---

## 2. pgvector Extension

### What is pgvector?

pgvector is an open-source PostgreSQL extension that adds vector data types, distance operators, and approximate nearest-neighbor (ANN) index types. It lets you store embeddings alongside relational data in a single database — no separate vector database needed.

### Version History

| Version | Max Dimensions | Key Changes |
|---------|---------------|-------------|
| **0.5** | 2,000 | Stable IVFFlat indexing |
| **0.6** | 2,000 | HNSW index support added |
| **0.7+** | 16,000 | Higher dimension limit, performance improvements |

### Installing pgvector on Azure Database for PostgreSQL Flexible Server

Before you can run `CREATE EXTENSION`, pgvector must be added to the server's allowlist:

```bash
# Step 1: Add pgvector to the azure.extensions allowlist
az postgres flexible-server parameter set \
  --resource-group myRG \
  --server-name myserver \
  --name azure.extensions \
  --value pgvector
```

```sql
-- Step 2: Create the extension in your database
CREATE EXTENSION vector;

-- Step 3: Verify installation and version
SELECT extversion FROM pg_extension WHERE extname = 'vector';
```

**Exam tip:** pgvector must be allowlisted in the `azure.extensions` server parameter before `CREATE EXTENSION vector` will succeed. If the exam shows a "permission denied" or "extension not available" error, check whether the allowlist step was performed. This is a two-step process unique to Azure managed PostgreSQL.

---

## 3. Vector Data Types and Storage

### The `vector` Type

pgvector adds a `vector(n)` data type where `n` is the number of dimensions. Each dimension is stored as a 32-bit float.

```sql
-- Declare a column for 1536-dimensional embeddings
CREATE TABLE documents (
    id SERIAL PRIMARY KEY,
    title TEXT NOT NULL,
    content TEXT,
    embedding vector(1536)
);
```

### Storage Format

| Property | Value |
|----------|-------|
| **Per-dimension size** | 4 bytes (float32) |
| **Overhead per vector** | 8 bytes |
| **Total per row** | (4 x dimensions) + 8 bytes |

### Storage Size Examples

| Embedding Model | Dimensions | Storage Per Vector |
|-----------------|------------|-------------------|
| text-embedding-ada-002 | 1,536 | 6,152 bytes (~6 KB) |
| text-embedding-3-small | 1,536 | 6,152 bytes (~6 KB) |
| text-embedding-3-large | 3,072 | 12,296 bytes (~12 KB) |
| text-embedding-3-large (reduced to 256) | 256 | 1,032 bytes (~1 KB) |

### Dimension Hard Limits

| pgvector Version | Maximum Dimensions |
|------------------|--------------------|
| 0.5 | 2,000 |
| 0.6 | 2,000 |
| 0.7+ | 16,000 |

**Exam tip:** Azure OpenAI text-embedding-ada-002 produces 1,536 dimensions, text-embedding-3-small produces 1,536, and text-embedding-3-large produces 3,072. All fit within every pgvector version. But 3,072 dimensions means ~12 KB per row just for the vector column. At 1 million rows, that is ~12 GB of vector data alone. Factor this into storage tier planning.

---

## 4. Embedding Generation with Azure OpenAI

### Model Choices

| Model | Dimensions | Notes |
|-------|-----------|-------|
| **text-embedding-ada-002** | 1,536 (fixed) | Legacy model, widely deployed |
| **text-embedding-3-small** | 1,536 (default) | Newer, better quality/cost ratio |
| **text-embedding-3-large** | 3,072 (default) | Highest quality; supports `dimensions` parameter to reduce output |

### The `dimensions` Parameter (text-embedding-3 only)

text-embedding-3-large uses **Matryoshka representation learning** (MRL): the most important information is concentrated in the first N dimensions. You can truncate the vector to a smaller size and still retain useful semantic signal.

| Reduced Dimensions | Trade-off |
|-------------------|-----------|
| 3,072 (full) | Maximum accuracy |
| 1,024 | Good accuracy, 3x less storage |
| 512 | Moderate accuracy, 6x less storage |
| 256 | Lower accuracy, 12x less storage, fastest search |

### Python SDK Usage

```python
from openai import AzureOpenAI

client = AzureOpenAI(
    api_key="your-api-key",
    api_version="2024-02-01",
    azure_endpoint="https://your-resource.openai.azure.com"
)

# Single text embedding
response = client.embeddings.create(
    input="How to deploy a container to Azure",
    model="text-embedding-ada-002"  # This is the deployment name
)

embedding = response.data[0].embedding  # list of 1536 floats
print(f"Dimensions: {len(embedding)}")  # 1536

# Batch embedding (multiple texts in one call)
texts = [
    "Azure Kubernetes Service overview",
    "Container Apps vs App Service",
    "Docker image best practices"
]

response = client.embeddings.create(
    input=texts,
    model="text-embedding-ada-002"
)

# Each text gets its own embedding
for item in response.data:
    print(f"Index: {item.index}, Dimensions: {len(item.embedding)}")
```

### Using text-embedding-3-large with Reduced Dimensions

```python
response = client.embeddings.create(
    input="How to deploy a container to Azure",
    model="text-embedding-3-large",
    dimensions=256  # Reduce from default 3072 to 256
)

embedding = response.data[0].embedding
print(f"Dimensions: {len(embedding)}")  # 256
```

### Response Structure

```
response.data              -> list of Embedding objects
response.data[0].embedding -> list[float] (the vector)
response.data[0].index     -> int (position in input batch)
response.usage.total_tokens -> int (tokens consumed)
```

### Batching Guidelines

- Send up to ~2,048 texts per API call (subject to token limits)
- Total tokens per request must stay under the model's context window
- Batch calls reduce HTTP overhead and improve throughput

**Exam tip:** text-embedding-3-large supports a `dimensions` parameter to reduce output dimensionality (e.g., 256, 512, 1024) using Matryoshka representation learning. Smaller vectors trade accuracy for speed and storage savings. text-embedding-ada-002 does NOT support this parameter.

---

## 5. Storing Embeddings in pgvector

### Table Schema

```sql
CREATE TABLE documents (
    id SERIAL PRIMARY KEY,
    title TEXT NOT NULL,
    content TEXT,
    embedding vector(1536),
    metadata JSONB DEFAULT '{}'::jsonb,
    created_at TIMESTAMPTZ DEFAULT NOW()
);
```

### Inserting Vectors with SQL

pgvector uses a bracket-delimited string literal format:

```sql
INSERT INTO documents (title, content, embedding)
VALUES (
    'Azure Container Apps',
    'Azure Container Apps is a serverless container platform...',
    '[0.0023, -0.0142, 0.0078, ...]'  -- 1536 comma-separated floats
);
```

### Python Integration with psycopg and pgvector Adapter

The `pgvector` Python package provides adapters that let you insert Python lists or numpy arrays directly as vector values — no manual string formatting needed.

```python
import psycopg
import numpy as np
from pgvector.psycopg import register_vector

# Connect and register the vector type
conn = psycopg.connect(
    host="myserver.postgres.database.azure.com",
    dbname="mydb",
    user="adminuser",
    password="secret",
    sslmode="require"
)
register_vector(conn)

# Insert a single embedding (list of floats from the API)
embedding = response.data[0].embedding  # list[float]

conn.execute(
    "INSERT INTO documents (title, content, embedding) VALUES (%s, %s, %s)",
    ("Azure AKS", "Azure Kubernetes Service is...", embedding)
)
conn.commit()
```

### Batch Insert Patterns

```python
# Pattern 1: executemany (simple, moderate performance)
data = [
    ("Doc 1", "Content 1", embedding_1),
    ("Doc 2", "Content 2", embedding_2),
    ("Doc 3", "Content 3", embedding_3),
]

cur = conn.cursor()
cur.executemany(
    "INSERT INTO documents (title, content, embedding) VALUES (%s, %s, %s)",
    data
)
conn.commit()

# Pattern 2: COPY (highest performance for bulk loading)
with cur.copy("COPY documents (title, content, embedding) FROM STDIN") as copy:
    for title, content, emb in data:
        copy.write_row((title, content, emb))
conn.commit()

# Pattern 3: execute_values with psycopg2 (legacy)
from psycopg2.extras import execute_values

execute_values(
    cur,
    "INSERT INTO documents (title, content, embedding) VALUES %s",
    data
)
conn.commit()
```

**Exam tip:** After calling `register_vector(conn)`, you can pass Python lists or numpy arrays directly as vector parameters. Without registration, you must format vectors as string literals like `'[0.1, 0.2, ...]'`. The `COPY` method is fastest for bulk loading thousands of rows.

---

## 6. Basic Similarity Search

### Distance Operators

pgvector provides three distance operators for comparing vectors:

| Operator | Distance Metric | Formula | Lower = More Similar? |
|----------|----------------|---------|----------------------|
| `<->` | L2 (Euclidean) | sqrt(sum((a_i - b_i)^2)) | Yes |
| `<=>` | Cosine distance | 1 - (a . b) / (\|\|a\|\| * \|\|b\|\|) | Yes |
| `<#>` | Negative inner product | -(a . b) | Yes (more negative = more similar) |

### Choosing the Right Operator

| Scenario | Recommended Operator | Reason |
|----------|---------------------|--------|
| **Text embeddings (Azure OpenAI)** | `<=>` cosine distance | Normalizes for vector magnitude |
| **Already-normalized vectors** | `<=>` or `<#>` | Equivalent rankings when vectors are unit-length |
| **Image embeddings** | `<->` L2 distance | Common in vision models |
| **Maximum inner product search** | `<#>` negative inner product | For models trained with dot-product similarity |

### SQL Examples

```sql
-- Find 5 most similar documents to a query embedding
SELECT id, title,
       embedding <=> '[0.0023, -0.0142, ...]'::vector AS distance
FROM documents
ORDER BY embedding <=> '[0.0023, -0.0142, ...]'::vector
LIMIT 5;

-- Using a subquery for the query vector
WITH query AS (
    SELECT embedding FROM documents WHERE id = 42
)
SELECT d.id, d.title,
       d.embedding <=> q.embedding AS distance
FROM documents d, query q
WHERE d.id != 42
ORDER BY d.embedding <=> q.embedding
LIMIT 10;

-- Cosine similarity (1 - cosine distance) as a percentage
SELECT id, title,
       1 - (embedding <=> '[0.0023, -0.0142, ...]'::vector) AS similarity
FROM documents
ORDER BY embedding <=> '[0.0023, -0.0142, ...]'::vector
LIMIT 5;
```

### Filtering with Metadata

```sql
-- Combine vector search with JSONB metadata filtering
SELECT id, title,
       embedding <=> $1 AS distance
FROM documents
WHERE metadata @> '{"category": "azure"}'
ORDER BY embedding <=> $1
LIMIT 5;
```

**Exam tip:** Cosine distance (`<=>`) is the most common operator for text embeddings because it normalizes for vector magnitude. Azure OpenAI embeddings are already L2-normalized (unit vectors), so cosine distance and negative inner product give equivalent rankings. If the exam asks which operator to use for Azure OpenAI embeddings, choose `<=>`.

---

## 7. Float32 Conversion Details

### API vs Storage Precision

| Stage | Data Type | Precision |
|-------|-----------|-----------|
| **Azure OpenAI API response** | Python float64 (double) | 64-bit |
| **pgvector storage** | float32 (single) | 32-bit |
| **Precision loss** | Negligible | ~7 decimal digits retained |

### Explicit Conversion

```python
import numpy as np

# Embedding from API is float64 by default
embedding = response.data[0].embedding  # list of Python floats (float64)

# Explicit conversion to float32 (optional — pgvector adapter handles this)
embedding_f32 = np.array(embedding, dtype=np.float32)

# Verify
print(f"Original:  {embedding[0]}")      # e.g., 0.002345678901234
print(f"Float32:   {embedding_f32[0]}")   # e.g., 0.0023456789
```

### Does Precision Loss Affect Search Quality?

No. Embedding models are trained with noise and regularization that far exceed float32 rounding. Research consistently shows no measurable difference in retrieval quality between float64 and float32 storage.

**Exam tip:** The pgvector psycopg adapter handles float64-to-float32 conversion automatically. You do not need to manually cast. If an exam question asks about precision loss when storing embeddings in pgvector, the answer is that it is negligible and does not affect search quality.

---

## 8. Batch Embedding Pipelines

### End-to-End Pattern

Building a production embedding pipeline involves four stages:

```
[Documents] --> [Chunk] --> [Embed via API] --> [Store in pgvector] --> [Verify]
```

### Step 1: Chunk Documents

Embedding models have token limits per input. Long documents must be split into chunks.

| Model | Max Input Tokens |
|-------|-----------------|
| text-embedding-ada-002 | 8,191 |
| text-embedding-3-small | 8,191 |
| text-embedding-3-large | 8,191 |

```python
def chunk_text(text, max_tokens=500, overlap=50):
    """Split text into overlapping chunks by token count."""
    import tiktoken
    enc = tiktoken.encoding_for_model("text-embedding-ada-002")
    tokens = enc.encode(text)
    chunks = []
    for i in range(0, len(tokens), max_tokens - overlap):
        chunk_tokens = tokens[i:i + max_tokens]
        chunks.append(enc.decode(chunk_tokens))
    return chunks
```

### Step 2: Batch API Calls with Retry Logic

```python
from openai import AzureOpenAI
from tenacity import retry, wait_exponential, stop_after_attempt

client = AzureOpenAI(
    api_key="your-key",
    api_version="2024-02-01",
    azure_endpoint="https://your-resource.openai.azure.com"
)

@retry(wait=wait_exponential(min=1, max=60), stop=stop_after_attempt(6))
def get_embeddings(texts, model="text-embedding-ada-002"):
    """Call the embeddings API with automatic retry on rate limit errors."""
    response = client.embeddings.create(input=texts, model=model)
    return [item.embedding for item in response.data]

# Process in batches of 100
batch_size = 100
all_embeddings = []
for i in range(0, len(chunks), batch_size):
    batch = chunks[i:i + batch_size]
    embeddings = get_embeddings(batch)
    all_embeddings.extend(embeddings)
```

### Step 3: Bulk Insert into PostgreSQL

```python
import psycopg
from pgvector.psycopg import register_vector

conn = psycopg.connect(conninfo)
register_vector(conn)

with conn.cursor() as cur:
    with cur.copy("COPY documents (title, content, embedding) FROM STDIN") as copy:
        for title, content, embedding in zip(titles, chunks, all_embeddings):
            copy.write_row((title, content, embedding))
conn.commit()
```

### Step 4: Verify

```sql
-- Check row count
SELECT COUNT(*) FROM documents;

-- Spot-check: find the closest document to itself (distance should be ~0)
SELECT id, title,
       embedding <=> (SELECT embedding FROM documents WHERE id = 1) AS distance
FROM documents
ORDER BY embedding <=> (SELECT embedding FROM documents WHERE id = 1)
LIMIT 3;
```

### Rate Limiting Considerations

| Limit | Typical Default |
|-------|----------------|
| **Tokens per minute (TPM)** | 120,000 (varies by deployment) |
| **Requests per minute (RPM)** | 720 (varies by deployment) |

### Common Retry Libraries

| Library | Usage |
|---------|-------|
| **tenacity** | `@retry(wait=wait_exponential(...))` decorator |
| **backoff** | `@backoff.on_exception(backoff.expo, ...)` decorator |
| **Built-in openai retry** | `AzureOpenAI(max_retries=3)` constructor parameter |

**Exam tip:** Azure OpenAI has rate limits measured in tokens per minute (TPM) and requests per minute (RPM). Use batching to reduce request count, and retry with exponential backoff to handle 429 (rate limit) responses. The `tenacity` library is the most commonly referenced retry library in Azure documentation and exam scenarios.
