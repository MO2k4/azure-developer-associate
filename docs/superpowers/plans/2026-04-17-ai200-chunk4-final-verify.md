# AI-200 Migration — Chunk 4: Final Verification & Commit

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

Goal: Verify all created/updated files exist, run basic checks on file lengths and counts, and perform final commits.

---

## Verification Steps

- [ ] Verify files exist and list directories:
  - 02-cosmos-db/01-cosmos-nosql-ai/
  - 05-backend-services/01-service-bus/
  - 05-backend-services/02-event-grid/
  - 05-backend-services/03-azure-functions/
  - 07-observability/01-opentelemetry/
  - 07-observability/02-logs-metrics-analysis/

- [ ] Check notes.md lengths and practice questions counts (target ranges documented in original plan).

- [ ] Run the provided `git` steps per topic to commit changes. Example:
  ```bash
  git add 02-cosmos-db/01-cosmos-nosql-ai/
  git commit -m "Reshape Cosmos DB content for AI/vector search focus (AI-200 chunk 4)"
  ```

- [ ] Final cleanup commit if adjustments were made:
  ```bash
  git add -A
  git commit -m "Chunk 4 verification and cleanup (AI-200 migration)"
  ```

Notes: Use subagents for parallel execution of file creation and verification. Run `wc -l` checks and `ls` as part of verification.
