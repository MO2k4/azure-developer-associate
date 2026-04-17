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
