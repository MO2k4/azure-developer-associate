# AI-200 Migration — Chunk 5: Review & Audit (split from chunk5-polish)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Review all practice questions across the learning paths, perform a cross-reference audit, and prepare final commit instructions.

**Architecture:** Audit and remediation steps across many files; may create replacement practice questions if counts fall below minimum.

**Tech Stack:** Markdown, shell (bash) checks

**Dependencies:** Chunks 1-4 must be completed first — all content must be in place before the polish pass.

---

## Task 9: Practice Question Review — AI-200 Reference Sweep

Review every `practice-questions.md` file across all 7 learning paths. The goal: ensure questions reference AI-200 context, not AZ-204-specific concepts. Content that is topically relevant to AI-200 (even if it originated in AZ-204) should be kept but have exam references updated.

### Files to review after chunks 1-4:

```
01-container-hosting/01-container-registry/practice-questions.md
01-container-hosting/02-app-service-containers/practice-questions.md
01-container-hosting/03-container-apps/practice-questions.md
01-container-hosting/04-aks-deployment/practice-questions.md
01-container-hosting/05-aks-configuration/practice-questions.md
01-container-hosting/06-aks-monitoring/practice-questions.md
02-cosmos-db/01-cosmos-nosql-ai/practice-questions.md
03-postgresql-vector-search/01-postgresql-fundamentals/practice-questions.md
03-postgresql-vector-search/02-pgvector-embeddings/practice-questions.md
03-postgresql-vector-search/03-vector-search-optimization/practice-questions.md
04-azure-managed-redis/01-redis-data-operations/practice-questions.md
04-azure-managed-redis/02-redis-event-messaging/practice-questions.md
04-azure-managed-redis/03-redis-vector-storage/practice-questions.md
05-backend-services/01-service-bus/practice-questions.md
05-backend-services/02-event-grid/practice-questions.md
05-backend-services/03-azure-functions/practice-questions.md
06-secrets-and-configuration/01-key-vault/practice-questions.md
06-secrets-and-configuration/02-app-configuration/practice-questions.md
07-observability/01-opentelemetry/practice-questions.md
07-observability/02-logs-metrics-analysis/practice-questions.md
```

- [ ] **Step 9.1:** For each practice-questions.md file listed above, read the file and check for:
  1. Any literal reference to "AZ-204" in headers, questions, or explanations -- replace with "AI-200"
  2. Questions about **Blob Storage** concepts (access tiers, lifecycle policies, SAS tokens for blobs, redundancy options, static website hosting, immutable storage) -- these are NOT on AI-200. Remove or rewrite to AI-200-relevant context.
  3. Questions about **API Management** (policies, subscription keys, APIM tiers, caching policies, CORS, self-hosted gateway) -- these are NOT on AI-200. Remove any that leaked through.
  4. Questions about **Event Hubs** (throughput units, partitions, capture, consumer groups, EventProcessorClient) -- these are NOT on AI-200. Remove any that leaked through.
  5. Questions about **Microsoft Graph** (batch requests, OData parameters, ConsistencyLevel header, Graph SDK) -- these are NOT on AI-200. Remove any that leaked through.
  6. Questions about **SAS tokens** (user delegation SAS, stored access policies, service SAS) -- these are NOT on AI-200. Remove any that leaked through.
  7. Verify that answer explanations do not say "on the AZ-204 exam" or similar phrases.

- [ ] **Step 9.2:** **Specific files most likely to have AZ-204-only content (from migration):**

  **`01-container-hosting/01-container-registry/practice-questions.md`** -- may contain ACI questions from old containerized solutions topic. The following ACI-specific questions (if present) should be REMOVED because ACI is not on AI-200:
  - Questions about ACI restart policies (`Always`, `Never`, `OnFailure`)
  - Questions about ACI volume types (`emptyDir`, `Azure Files`, `secret`, `gitRepo`)
  - Questions about ACI multi-container group OS restrictions (Linux only)
  - Questions about ACI deployment formats (YAML vs ARM template)
  - Questions about ACI persistent storage

  ACR and Container Apps questions should be KEPT.

  **`01-container-hosting/02-app-service-containers/practice-questions.md`** -- may contain App Service questions not related to container deployment. The following should be REMOVED or REWRITTEN:
  - Questions about non-container deployment methods (ZIP deploy, Run from Package) unless containerized
  - Questions about App Service diagnostic logging auto-disable behavior (12-hour Windows behavior)
  - Questions about Hybrid Connections
  - Questions about auto-swap (Windows-only feature)

  Keep: container deployment, deployment slots for containers, scaling, VNet integration.

  **`05-backend-services/02-event-grid/practice-questions.md`** -- may contain Event Hubs questions from old event-based-solutions topic. REMOVE all Event Hubs questions:
  - Questions about partition keys for ordering in Event Hubs
  - Questions about EventProcessorClient and checkpoint stores
  - Questions about Event Hubs Capture (Avro format)
  - Questions about throughput units
  - Questions about TryAdd() on EventDataBatch
  - Questions about Event Hubs consumer groups

  Keep: all Event Grid questions.

  **`06-secrets-and-configuration/01-key-vault/practice-questions.md`** -- may contain questions about SAS tokens or Microsoft Graph. REMOVE:
  - Questions about SAS token types (user delegation, service, account SAS)
  - Questions about stored access policies on blob containers
  - Questions about Microsoft Graph batch requests, OData parameters, or ConsistencyLevel header
  - Questions about Microsoft Graph SDK
  - Questions about OAuth flows (authorization code, implicit, client credentials, device code, on-behalf-of) -- these are auth topics not covered in AI-200 Key Vault context

  Keep: all Key Vault, managed identity, and App Configuration questions.

- [ ] **Step 9.3:** For any question removed, verify the total question count per file stays at a minimum of 10. If removing questions brings the count below 10, add replacement questions on AI-200-relevant topics for that file. New questions should follow the established style (scenario-based, 4 options A-D, detailed explanation in `<details>` block).

- [ ] **Step 9.4:** Do a global find-and-replace of "AZ-204" -> "AI-200" across all practice-questions.md files. Also update references in answer explanations that say "frequently tested on the AZ-204 exam" to "frequently tested on the AI-200 exam."

---

## Task 10: Cross-Reference Audit

- [ ] **Step 10.1:** Read the root `README.md` and verify it has been updated for AI-200 (by Chunk 1). Confirm:
  - Title references AI-200, not AZ-204
  - Exam info table shows AI-200 details
  - Domain table links to the 7 learning paths (`01-container-hosting/` through `07-observability/`)
  - Study plan references AI-200 topics
  - Official resources point to AI-200 links

  If the root README still references AZ-204, this is a Chunk 1 issue -- flag it but do not rewrite (it should already be done).

- [ ] **Step 10.2:** For each of the 7 learning path directories, read the `README.md` and verify:
  - It links to all subtopic directories that exist
  - It does not link to subtopic directories that do not exist
  - The title and description reference AI-200, not AZ-204
  - The "Files" table lists the standard 5-file pattern

  **Files to check:**
  ```
  01-container-hosting/README.md
  02-cosmos-db/README.md
  03-postgresql-vector-search/README.md
  04-azure-managed-redis/README.md
  05-backend-services/README.md
  06-secrets-and-configuration/README.md
  07-observability/README.md
  ```

- [ ] **Step 10.3:** For each subtopic directory, verify that all 5 standard files exist:
  ```bash
  # Run this check for each subtopic directory
  for dir in \
    01-container-hosting/01-container-registry \
    01-container-hosting/02-app-service-containers \
    01-container-hosting/03-container-apps \
    01-container-hosting/04-aks-deployment \
    01-container-hosting/05-aks-configuration \
    01-container-hosting/06-aks-monitoring \
    02-cosmos-db/01-cosmos-nosql-ai \
    03-postgresql-vector-search/01-postgresql-fundamentals \
    03-postgresql-vector-search/02-pgvector-embeddings \
    03-postgresql-vector-search/03-vector-search-optimization \
    04-azure-managed-redis/01-redis-data-operations \
    04-azure-managed-redis/02-redis-event-messaging \
    04-azure-managed-redis/03-redis-vector-storage \
    05-backend-services/01-service-bus \
    05-backend-services/02-event-grid \
    05-backend-services/03-azure-functions \
    06-secrets-and-configuration/01-key-vault \
    06-secrets-and-configuration/02-app-configuration \
    07-observability/01-opentelemetry \
    07-observability/02-logs-metrics-analysis; do
    echo "--- $dir ---"
    for file in README.md notes.md cheat-sheet.md practice-questions.md hands-on-lab.md; do
      if [ -f "$dir/$file" ]; then echo "  OK: $file"; else echo "  MISSING: $file"; fi
    done
  done
  ```

  Fix any missing files by creating them with appropriate content matching the established style.

- [ ] **Step 10.4:** Verify `code-examples/` directories exist where referenced. Run:
  ```bash
  # Find all references to code-examples/ in markdown files
  grep -r "code-examples" --include="*.md" -l
  ```
  For each file that references `code-examples/`, verify the directory exists. If a `code-examples/` directory is referenced but does not exist, create an empty directory with a placeholder `.gitkeep` file, or remove the reference if no code examples are needed.

- [ ] **Step 10.5:** Global consistency check -- scan all markdown files for remaining "AZ-204" references:
  ```bash
  grep -r "AZ-204" --include="*.md" -l
  ```
  Files that should still contain "AZ-204":
  - `docs/az204-to-ai200-transition.md` (the transition article references both exams by design)
  - `archive/az-204/` files (archived content is intentionally preserved as-is)
  - `docs/superpowers/specs/2026-04-17-az204-to-ai200-migration-design.md` (design spec)
  - `docs/superpowers/plans/` (plan files reference both exams)

  All other files should use "AI-200" exclusively. Fix any that still say "AZ-204."

- [ ] **Step 10.6:** Verify the `archive/az-204/` directory exists and contains:
  - `README.md` explaining what the archive is
  - `02-blob-storage/` (archived Blob Storage content)
  - `01-api-management/` (archived API Management content)
  - `02-event-hubs/` (archived Event Hubs content)
  - `03-graph-and-sas/` (archived Graph + SAS content)

  If any are missing, flag as a Chunk 1 issue.

---

## Task 11: Final Commit

- [ ] **Step 11.1:** Run `git status` to see all changed files.

- [ ] **Step 11.2:** Run `git diff` to review all changes.

- [ ] **Step 11.3:** Stage all changed files and create a single commit:
  ```bash
  git add -A
  git commit -m "Complete AI-200 migration chunk 5: expand Key Vault and App Configuration, review practice questions, cross-reference audit"
  ```

---

**Notes:**
- This plan file contains high-level review actions and file lists. Use the `task` or `explore` subagents for large parallel sweeps when appropriate.
