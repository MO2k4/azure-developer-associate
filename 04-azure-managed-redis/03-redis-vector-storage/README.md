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
