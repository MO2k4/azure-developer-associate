# AI-200 Chunk 3 — Vector Search Optimization

Overview

This plan covers vector search algorithms and optimization in PostgreSQL/pgvector: IVFFlat vs HNSW, indexing strategies, distance metrics, batch build considerations, and performance tuning.

Goal

- Teach how to select and tune vector indexes and how data characteristics affect indexing and query performance.

Planned deliverables (5-file treatment)

- README.md
- notes.md (algorithm descriptions, build vs query tradeoffs)
- cheat-sheet.md (index creation commands, parameter recommendations)
- practice-questions.md
- hands-on-lab.md
- code-examples/vector_search_optimization.py

Checklist

- [ ] README.md with learning objectives
- [ ] notes.md covering IVFFlat/HNSW behaviors and build-time considerations
- [ ] cheat-sheet.md with index tuning snippets and metric conventions (cosine vs euclidean)
- [ ] practice-questions.md
- [ ] hands-on-lab.md with experiments measuring recall vs latency
- [ ] Add code-examples/vector_search_optimization.py

Notes & gotchas

- Emphasize that IVFFlat requires data & training to be useful; HNSW is always incremental but has memory considerations
- Document pgvector max dims and impact on index choice

(Full original content preserved in the monolithic source; this file isolates search-optimization tasks.)