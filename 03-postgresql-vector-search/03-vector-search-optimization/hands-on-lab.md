# Hands-On Labs - Vector Search Optimization

## Prerequisites

- An active Azure subscription
- Azure CLI installed and configured (`az login`)
- psql client installed (or use Azure Cloud Shell)
- Python 3.10+ with pip
- A terminal (bash or zsh)
- Completed Labs from Module 01 (PostgreSQL Fundamentals) or an existing Flexible Server

### Initial Setup

```bash
# Set variables (reuse from previous labs or create new)
RESOURCE_GROUP="ai200-postgresql-lab"
LOCATION="eastus"
SERVER_NAME="ai200pg$RANDOM"
ADMIN_USER="pgadmin"
ADMIN_PASSWORD="P@ssw0rd$(date +%s | tail -c 5)!"
DB_NAME="vectordb"

# Create resource group (skip if reusing from previous lab)
az group create --name $RESOURCE_GROUP --location $LOCATION

# Create Flexible Server with Memory Optimized tier (recommended for vector workloads)
az postgres flexible-server create \
  --resource-group $RESOURCE_GROUP \
  --name $SERVER_NAME \
  --location $LOCATION \
  --tier MemoryOptimized \
  --sku-name Standard_E4ds_v5 \
  --storage-size 128 \
  --version 16 \
  --admin-user $ADMIN_USER \
  --admin-password "$ADMIN_PASSWORD" \
  --public-access 0.0.0.0 \
  --yes

# Add your client IP to firewall
MY_IP=$(curl -s ifconfig.me)
az postgres flexible-server firewall-rule create \
  --resource-group $RESOURCE_GROUP \
  --name $SERVER_NAME \
  --rule-name AllowMyIP \
  --start-ip-address $MY_IP \
  --end-ip-address $MY_IP

# Allowlist pgvector extension
az postgres flexible-server parameter set \
  --resource-group $RESOURCE_GROUP \
  --server-name $SERVER_NAME \
  --name azure.extensions --value pgvector

# Create database
az postgres flexible-server db create \
  --resource-group $RESOURCE_GROUP \
  --server-name $SERVER_NAME \
  --database-name $DB_NAME

# Install Python dependencies
pip install "psycopg[binary]" pgvector numpy
```

---

## Lab 1: Generate Test Data and Create Indexes

### Objective

Create a table with random vectors, build both IVFFlat and HNSW indexes, and compare build times.

### Step 1.1: Connect and Set Up pgvector

```bash
psql "host=$SERVER_NAME.postgres.database.azure.com \
  port=5432 dbname=$DB_NAME user=$ADMIN_USER \
  password=$ADMIN_PASSWORD sslmode=require"
```

```sql
-- Enable pgvector
CREATE EXTENSION IF NOT EXISTS vector;

-- Create a table for vector experiments
CREATE TABLE vec_items (
    id SERIAL PRIMARY KEY,
    content TEXT,
    embedding vector(256)
);
```

We use 256 dimensions for faster lab execution. Production workloads typically use 1536.

### Step 1.2: Insert Random Vectors

```sql
-- Insert 100,000 random vectors (takes ~30 seconds)
INSERT INTO vec_items (content, embedding)
SELECT
    'document_' || i,
    ('[' || array_to_string(
        ARRAY(SELECT round(random()::numeric, 4) FROM generate_series(1, 256)),
        ','
    ) || ']')::vector(256)
FROM generate_series(1, 100000) AS i;

-- Verify row count
SELECT count(*) FROM vec_items;
```

**Expected output:**
```
 count
--------
 100000
```

### Step 1.3: Build an HNSW Index and Measure Build Time

```sql
-- Time the HNSW index build
\timing on

SET maintenance_work_mem = '512MB';

CREATE INDEX idx_hnsw ON vec_items
USING hnsw (embedding vector_cosine_ops)
WITH (m = 16, ef_construction = 64);

\timing off
```

**Expected output (approximate):**
```
CREATE INDEX
Time: 15000.000 ms (00:15.000)
```

Record this time for comparison.

### Step 1.4: Build an IVFFlat Index and Measure Build Time

```sql
\timing on

-- lists = rows/1000 = 100
CREATE INDEX idx_ivfflat ON vec_items
USING ivfflat (embedding vector_cosine_ops)
WITH (lists = 100);

\timing off
```

**Expected output (approximate):**
```
CREATE INDEX
Time: 5000.000 ms (00:05.000)
```

IVFFlat builds faster than HNSW. Record this time for comparison.

### Step 1.5: Compare Index Sizes

```sql
SELECT indexname, pg_size_pretty(pg_relation_size(indexname::regclass)) AS size
FROM pg_indexes
WHERE tablename = 'vec_items' AND indexname LIKE 'idx_%';
```

**Expected output (approximate):**
```
  indexname   |  size
--------------+--------
 idx_hnsw     | 180 MB
 idx_ivfflat  | 110 MB
```

HNSW indexes are typically larger due to the graph connections stored per node.

---

## Lab 2: Measure Recall vs Latency

### Objective

Compare query recall and latency between IVFFlat and HNSW with different parameter settings.

### Step 2.1: Establish Ground Truth with Exact Search

```sql
-- Pick a query vector (use the embedding from row id=1)
-- First, get exact nearest neighbors (sequential scan = ground truth)
SET enable_indexscan = off;
SET enable_bitmapscan = off;

SELECT id, embedding <=> (SELECT embedding FROM vec_items WHERE id = 1) AS distance
FROM vec_items
WHERE id != 1
ORDER BY embedding <=> (SELECT embedding FROM vec_items WHERE id = 1)
LIMIT 20;

SET enable_indexscan = on;
SET enable_bitmapscan = on;
```

Record the 20 IDs returned — these are the true nearest neighbors.

### Step 2.2: Test HNSW with Different ef_search Values

```sql
-- Drop IVFFlat to ensure HNSW is used
DROP INDEX idx_ivfflat;

-- ef_search = 10 (low recall, fast)
SET hnsw.ef_search = 10;
EXPLAIN ANALYZE
SELECT id, embedding <=> (SELECT embedding FROM vec_items WHERE id = 1) AS distance
FROM vec_items
WHERE id != 1
ORDER BY embedding <=> (SELECT embedding FROM vec_items WHERE id = 1)
LIMIT 20;

-- ef_search = 40 (default)
SET hnsw.ef_search = 40;
EXPLAIN ANALYZE
SELECT id, embedding <=> (SELECT embedding FROM vec_items WHERE id = 1) AS distance
FROM vec_items
WHERE id != 1
ORDER BY embedding <=> (SELECT embedding FROM vec_items WHERE id = 1)
LIMIT 20;

-- ef_search = 200 (high recall, slower)
SET hnsw.ef_search = 200;
EXPLAIN ANALYZE
SELECT id, embedding <=> (SELECT embedding FROM vec_items WHERE id = 1) AS distance
FROM vec_items
WHERE id != 1
ORDER BY embedding <=> (SELECT embedding FROM vec_items WHERE id = 1)
LIMIT 20;
```

Compare the IDs returned at each ef_search level against the ground truth from Step 2.1.

**Expected observations:**
- ef_search=10: fast (~1-2 ms), may miss some true neighbors
- ef_search=40: moderate speed (~2-5 ms), most neighbors found
- ef_search=200: slower (~5-10 ms), all or nearly all neighbors found

### Step 2.3: Test IVFFlat with Different Probes Values

```sql
-- Recreate IVFFlat, drop HNSW
DROP INDEX idx_hnsw;
CREATE INDEX idx_ivfflat ON vec_items
USING ivfflat (embedding vector_cosine_ops)
WITH (lists = 100);

-- probes = 1 (default, low recall)
SET ivfflat.probes = 1;
EXPLAIN ANALYZE
SELECT id, embedding <=> (SELECT embedding FROM vec_items WHERE id = 1) AS distance
FROM vec_items
WHERE id != 1
ORDER BY embedding <=> (SELECT embedding FROM vec_items WHERE id = 1)
LIMIT 20;

-- probes = 10 (sqrt(100))
SET ivfflat.probes = 10;
EXPLAIN ANALYZE
SELECT id, embedding <=> (SELECT embedding FROM vec_items WHERE id = 1) AS distance
FROM vec_items
WHERE id != 1
ORDER BY embedding <=> (SELECT embedding FROM vec_items WHERE id = 1)
LIMIT 20;

-- probes = 50 (high recall, slower)
SET ivfflat.probes = 50;
EXPLAIN ANALYZE
SELECT id, embedding <=> (SELECT embedding FROM vec_items WHERE id = 1) AS distance
FROM vec_items
WHERE id != 1
ORDER BY embedding <=> (SELECT embedding FROM vec_items WHERE id = 1)
LIMIT 20;
```

**Expected observations:**
- probes=1: very fast (~0.5 ms), many neighbors missing
- probes=10: moderate speed (~2-4 ms), most neighbors found
- probes=50: slower (~8-15 ms), nearly all neighbors found

---

## Lab 3: Verify Operator Class Alignment

### Objective

Demonstrate that mismatched operator classes cause the index to be ignored.

### Step 3.1: Create a Cosine Distance Index

```sql
-- Ensure we have a cosine index
DROP INDEX IF EXISTS idx_ivfflat;
CREATE INDEX idx_cosine ON vec_items
USING hnsw (embedding vector_cosine_ops);
```

### Step 3.2: Query with Matching Operator

```sql
-- Cosine operator <=> matches vector_cosine_ops → index used
EXPLAIN ANALYZE
SELECT id FROM vec_items
ORDER BY embedding <=> (SELECT embedding FROM vec_items WHERE id = 1)
LIMIT 10;
```

**Expected output:** Look for `Index Scan using idx_cosine` in the plan.

### Step 3.3: Query with Mismatched Operator

```sql
-- L2 operator <-> does NOT match vector_cosine_ops → sequential scan
EXPLAIN ANALYZE
SELECT id FROM vec_items
ORDER BY embedding <-> (SELECT embedding FROM vec_items WHERE id = 1)
LIMIT 10;
```

**Expected output:** Look for `Seq Scan` in the plan — the index is ignored.

### Step 3.4: Fix the Mismatch

```sql
-- Option 1: Change the query to use cosine distance
SELECT id FROM vec_items
ORDER BY embedding <=> (SELECT embedding FROM vec_items WHERE id = 1)
LIMIT 10;

-- Option 2: Create an L2 index
CREATE INDEX idx_l2 ON vec_items
USING hnsw (embedding vector_l2_ops);

-- Now L2 queries use the index
EXPLAIN ANALYZE
SELECT id FROM vec_items
ORDER BY embedding <-> (SELECT embedding FROM vec_items WHERE id = 1)
LIMIT 10;
```

---

## Lab 4: Hybrid Search with Full-Text Filtering

### Objective

Combine full-text keyword filtering with vector similarity ranking.

### Step 4.1: Add Searchable Content

```sql
-- Update some rows with meaningful content
UPDATE vec_items SET content = 'Azure OpenAI provides GPT models for text generation' WHERE id = 1;
UPDATE vec_items SET content = 'Azure Cognitive Search enables full-text and vector search' WHERE id = 2;
UPDATE vec_items SET content = 'PostgreSQL with pgvector supports vector similarity search' WHERE id = 3;
UPDATE vec_items SET content = 'Azure Functions is a serverless compute service' WHERE id = 4;
UPDATE vec_items SET content = 'Azure OpenAI embeddings convert text to vector representations' WHERE id = 5;

-- Add a tsvector column with GIN index
ALTER TABLE vec_items ADD COLUMN content_tsv tsvector
    GENERATED ALWAYS AS (to_tsvector('english', coalesce(content, ''))) STORED;
CREATE INDEX idx_fts ON vec_items USING GIN (content_tsv);
```

### Step 4.2: Run a Hybrid Query

```sql
-- Filter by keyword "Azure OpenAI", rank by vector similarity
EXPLAIN ANALYZE
SELECT id, content,
    embedding <=> (SELECT embedding FROM vec_items WHERE id = 1) AS distance
FROM vec_items
WHERE content_tsv @@ plainto_tsquery('english', 'Azure OpenAI')
ORDER BY embedding <=> (SELECT embedding FROM vec_items WHERE id = 1)
LIMIT 5;
```

**Expected output:**
```
 id |                         content                          |      distance
----+----------------------------------------------------------+--------------------
  1 | Azure OpenAI provides GPT models for text generation     | 0
  5 | Azure OpenAI embeddings convert text to vector represe.. | 0.123...
```

The query filters by keyword first (GIN index), then ranks the matching rows by vector similarity (HNSW index on ORDER BY).

---

## Cleanup

```bash
# Delete the entire resource group
az group delete --name $RESOURCE_GROUP --yes --no-wait

echo "Cleanup initiated. Resource group deletion runs in the background."
```

**Expected output:**
```
Cleanup initiated. Resource group deletion runs in the background.
```

---

## Lab Summary

| Lab | Key Skills Practiced |
|-----|---------------------|
| Lab 1 | HNSW vs IVFFlat index build time and size comparison |
| Lab 2 | Recall vs latency measurement with probes and ef_search tuning |
| Lab 3 | Operator class alignment verification with EXPLAIN ANALYZE |
| Lab 4 | Hybrid search combining full-text filtering with vector ranking |
