# Practice Questions - Vector Search Optimization

## Question 1 - Index Type Selection

You are building a document search application that receives new documents continuously throughout the day. Each document generates a 1536-dimension embedding stored in pgvector. You need the highest possible recall without scheduled maintenance windows. Which index type should you use?

- A) IVFFlat with lists = 1000
- B) HNSW with default parameters
- C) GIN index
- D) B-tree index

<details>
<summary>Answer</summary>

**B) HNSW with default parameters**

HNSW is designed for incremental inserts — new vectors are added to the graph without degrading recall over time. IVFFlat requires periodic rebuilds as new data skews the cluster distribution. GIN indexes are for full-text and JSONB, not vector similarity. B-tree indexes do not support vector distance operations.

</details>

---

## Question 2 - IVFFlat Lists Parameter

You have a table with 4 million vector embeddings and need to create an IVFFlat index. What is the recommended value for the `lists` parameter?

- A) 100
- B) 1000
- C) 2000
- D) 4000

<details>
<summary>Answer</summary>

**C) 2000**

For tables with >= 1M rows, the guideline is `lists = sqrt(rows)`. sqrt(4,000,000) = 2,000. Using too few lists (100, 1000) creates large clusters that are slow to scan. Using too many lists (4000) creates clusters that are too small, increasing overhead without benefit.

</details>

---

## Question 3 - Operator Class Mismatch

You create the following index and run the query below. The query performs a sequential scan instead of using the index. What is the problem?

```sql
CREATE INDEX idx_vec ON items USING hnsw (embedding vector_cosine_ops);
SELECT * FROM items ORDER BY embedding <-> '[0.1, 0.2, ...]' LIMIT 10;
```

- A) HNSW indexes do not support LIMIT queries
- B) The operator class `vector_cosine_ops` does not match the `<->` (L2) operator
- C) The index needs to be rebuilt with REINDEX
- D) The table has too few rows for the index to be used

<details>
<summary>Answer</summary>

**B) The operator class `vector_cosine_ops` does not match the `<->` (L2) operator**

The index was built with `vector_cosine_ops`, which only accelerates the `<=>` (cosine distance) operator. The query uses `<->` (L2 distance), which requires `vector_l2_ops`. The fix is either to change the query to use `<=>` or to create an index with `vector_l2_ops`.

</details>

---

## Question 4 - IVFFlat Probes

Your IVFFlat index has `lists = 400`. Queries are fast but returning poor results — many relevant documents are missing. What should you do?

- A) Increase `ivfflat.probes` from the default of 1
- B) Decrease the number of lists
- C) Switch to a B-tree index
- D) Add more data to the table

<details>
<summary>Answer</summary>

**A) Increase `ivfflat.probes` from the default of 1**

The default `probes = 1` means only one cluster is searched per query, which often misses relevant vectors in other clusters. Increasing probes (guideline: start with `sqrt(lists)` = 20) searches more clusters, improving recall at the cost of slightly higher latency. A good starting point here would be `SET ivfflat.probes = 20`.

</details>

---

## Question 5 - Index Build Performance

You need to build an HNSW index on a table with 5 million 1536-dimension vectors. The build is running extremely slowly. Which server parameter should you increase to speed up the build?

- A) `shared_buffers`
- B) `work_mem`
- C) `maintenance_work_mem`
- D) `effective_cache_size`

<details>
<summary>Answer</summary>

**C) `maintenance_work_mem`**

`maintenance_work_mem` controls the memory available for maintenance operations like index creation, VACUUM, and REINDEX. The default of 64 MB is too low for large vector index builds, causing the operation to spill to disk. Increasing to 1-2 GB significantly speeds up the build. `work_mem` affects query operations, not index builds. `shared_buffers` and `effective_cache_size` affect query planning and caching, not index construction.

</details>

---

## Question 6 - HNSW ef_search

You run the following query and get exactly 50 results, but some expected nearest neighbors are missing:

```sql
SET hnsw.ef_search = 40;
SELECT * FROM items ORDER BY embedding <=> query_vec LIMIT 50;
```

What is the most likely cause?

- A) The HNSW index is corrupted
- B) `ef_search` (40) is less than LIMIT (50), so the candidate pool is too small
- C) The cosine distance operator is wrong for this data
- D) The table does not have enough rows

<details>
<summary>Answer</summary>

**B) `ef_search` (40) is less than LIMIT (50), so the candidate pool is too small**

`ef_search` controls the size of the dynamic candidate list during HNSW search. When `ef_search < LIMIT`, the search cannot explore enough candidates to fill the result set with the best matches. The fix is to set `ef_search` to at least the LIMIT value, e.g., `SET hnsw.ef_search = 100`.

</details>

---

## Question 7 - Batch Load Strategy

You are loading 2 million embeddings into a new table. Which approach results in the fastest total time?

- A) Create the HNSW index first, then INSERT rows one at a time
- B) Create the HNSW index first, then COPY all rows
- C) COPY all rows first, then CREATE the HNSW index
- D) INSERT rows one at a time without any index

<details>
<summary>Answer</summary>

**C) COPY all rows first, then CREATE the HNSW index**

Building the index after loading data is faster because: (1) COPY without an index has no index maintenance overhead per row, (2) HNSW can build the graph more efficiently in bulk than through incremental inserts, and (3) you can increase `maintenance_work_mem` for the index build. Creating the index first means every INSERT/COPY row triggers an index update, which is significantly slower.

</details>

---

## Question 8 - IVFFlat Empty Table

A developer creates the following index on an empty table, then inserts 10,000 vectors. Queries using the index return no results. What went wrong?

```sql
CREATE TABLE items (id SERIAL, embedding vector(1536));
CREATE INDEX ON items USING ivfflat (embedding vector_cosine_ops) WITH (lists = 100);
-- Then: INSERT 10,000 rows
```

- A) IVFFlat does not support 1536 dimensions
- B) IVFFlat cannot build meaningful clusters on an empty table, so the index is non-functional
- C) The INSERT statements bypassed the index
- D) The `lists` value is too high for 10,000 rows

<details>
<summary>Answer</summary>

**B) IVFFlat cannot build meaningful clusters on an empty table, so the index is non-functional**

IVFFlat uses k-means clustering during index creation. With zero vectors, k-means cannot compute centroids, resulting in an index with empty clusters. Vectors inserted afterward are assigned to clusters, but queries still fail because the cluster structure is meaningless. The fix is to drop and recreate the index after data is loaded. HNSW does not have this problem — it can be created on an empty table.

</details>

---

## Question 9 - Hybrid Search

You want to combine keyword filtering with vector similarity search. Your table has a `content` column and an `embedding` column with an HNSW index. Which approach is correct?

- A) Use a WHERE clause with LIKE on content, then ORDER BY the vector distance
- B) Create a GIN index on a tsvector column, filter with `@@`, then ORDER BY the vector distance
- C) Use two separate queries and merge results in application code
- D) Vector indexes cannot be combined with other filters

<details>
<summary>Answer</summary>

**B) Create a GIN index on a tsvector column, filter with `@@`, then ORDER BY the vector distance**

PostgreSQL full-text search with `tsvector`, `@@`, and GIN indexes is the performant way to do keyword filtering. Combined with vector ORDER BY, this provides hybrid search — keyword precision plus semantic ranking. LIKE without indexes is a sequential scan. While merging in application code works, it is less efficient than database-level filtering. Vector indexes can be combined with other filters and indexes.

</details>

---

## Question 10 - Dimension Reduction

Your application uses `text-embedding-3-small` with 1536 dimensions. You want to reduce storage and improve query speed. Which approach is valid?

- A) Truncate the vector by keeping only the first 512 values in application code
- B) Use the `dimensions` parameter in the Azure OpenAI API call to generate 512-dimension embeddings
- C) Cast the vector to `vector(512)` in PostgreSQL to drop trailing dimensions
- D) Use `text-embedding-ada-002` which supports shorter dimensions

<details>
<summary>Answer</summary>

**B) Use the `dimensions` parameter in the Azure OpenAI API call to generate 512-dimension embeddings**

`text-embedding-3-small` and `text-embedding-3-large` support the `dimensions` parameter, which uses Matryoshka representation learning to produce shorter embeddings that preserve most of the semantic information. Simply truncating in application code (A) or casting in PostgreSQL (C) discards information without the model's learned projection. `text-embedding-ada-002` (D) does not support the `dimensions` parameter — it always outputs 1536 dimensions.

</details>
