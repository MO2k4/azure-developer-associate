# AI-200 Chunk 3 — pgvector Embeddings

Overview

Focused plan for pgvector embeddings: embedding creation, storage, retrieval, dimension/format guidance and Azure PG extension notes.

Goal

- Teach embedding generation, vector storage with pgvector, and azure-specific constraints (allowlist, pgvector >=0.7 notes).

Planned deliverables (5-file treatment)

- README.md
- notes.md (embedding formats, dimension limits, float32 bytes)
- cheat-sheet.md (psql commands, CREATE EXTENSION pgvector, pgvector index types)
- practice-questions.md
- hands-on-lab.md
- code-examples/pgvector_examples.py

Checklist

- [x] README.md with embeddings overview and prerequisites
- [x] notes.md on embedding pipelines, batching, and conversion to float32
- [x] cheat-sheet.md with SQL examples and extension installation hints
- [x] practice-questions.md
- [x] hands-on-lab.md with embedding generation and verification
- [x] Add code-examples/pgvector_examples.py

Notes & gotchas

- Call out pgvector version requirements and azure.extensions allowlist
- Explain pgvector dimension hard limits and conversion details

(Full original content preserved in the monolithic source; this focused plan targets embedding-specific deliverables.)