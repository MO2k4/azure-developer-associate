# AZ-204 to AI-200 Repository Migration — Design Spec

**Date:** 2026-04-17
**Status:** Draft
**Author:** Martin + Claude

## Context

The AZ-204 (Developing Solutions for Microsoft Azure) certification retires July 31, 2026. Its replacement is AI-200 (Azure AI Cloud Developer Associate), with beta launched April 2, 2026 and GA expected July 2026. This repository is a comprehensive AZ-204 study guide (90 files, 5 domains, 11 topics) that needs to be restructured for AI-200 while also producing an article about the transition.

## Goals

1. Restructure the repo to serve as an AI-200 study guide, mapped to the 7 learning paths of the AI-200T00 course
2. Write a transition article (`docs/az204-to-ai200-transition.md`) covering the strategic shift and practical gap analysis
3. Archive removed AZ-204 content (not delete)
4. Deliver in 5 independently shippable chunks

## Decisions

- **Structure:** Maps 1:1 to AI-200T00's 7 learning paths (Approach A — incremental migration)
- **New content depth:** Full 5-file treatment (notes, cheat sheet, practice questions, hands-on lab, code examples)
- **Article tone:** Strategic context + practical gap analysis + study recommendations
- **Removed content:** Archived to `archive/az-204/`
- **Language:** C# primary, Python where it's the natural fit (pgvector, embeddings, Redis vectors)
- **Article location:** `docs/az204-to-ai200-transition.md`

## Repository Structure

```
azure-developer-associate/
├── README.md                                    # AI-200 overview, study plan, exam info
├── docs/
│   └── az204-to-ai200-transition.md             # Transition article
├── archive/
│   └── az-204/
│       ├── README.md                            # Explains what this archive is
│       ├── 02-blob-storage/                     # From 02-azure-storage/02-blob-storage
│       ├── 01-api-management/                   # From 05-connect-consume-services/01-api-management
│       ├── 02-event-hubs/                       # Event Hubs from 02-event-based-solutions
│       └── 03-graph-and-sas/                    # Graph + SAS from 03-azure-security/01-auth
├── 01-container-hosting/
│   ├── README.md
│   ├── 01-container-registry/                   # MIGRATED (expand ACR tasks)
│   ├── 02-app-service-containers/               # NARROWED (container deployment only)
│   ├── 03-container-apps/                       # EXPANDED (KEDA, revisions, scaling)
│   ├── 04-aks-deployment/                       # NEW
│   ├── 05-aks-configuration/                    # NEW
│   └── 06-aks-monitoring/                       # NEW
├── 02-cosmos-db/
│   ├── README.md
│   └── 01-cosmos-nosql-ai/                      # RESHAPED (vector/AI focus)
├── 03-postgresql-vector-search/
│   ├── README.md
│   ├── 01-postgresql-fundamentals/              # NEW (Python)
│   ├── 02-pgvector-embeddings/                  # NEW (Python)
│   └── 03-vector-search-optimization/           # NEW (Python)
├── 04-azure-managed-redis/
│   ├── README.md
│   ├── 01-redis-data-operations/                # NEW (C#)
│   ├── 02-redis-event-messaging/                # NEW (C#)
│   └── 03-redis-vector-storage/                 # NEW (Python)
├── 05-backend-services/
│   ├── README.md
│   ├── 01-service-bus/                          # MIGRATED (add dead-letter patterns)
│   ├── 02-event-grid/                           # MIGRATED (add CloudEvents)
│   └── 03-azure-functions/                      # MIGRATED (add managed identity focus)
├── 06-secrets-and-configuration/
│   ├── README.md
│   ├── 01-key-vault/                            # MIGRATED (expand rotation, caching)
│   └── 02-app-configuration/                    # MIGRATED (expand feature flags)
└── 07-observability/
    ├── README.md
    ├── 01-opentelemetry/                        # NEW (C#)
    └── 02-logs-metrics-analysis/                # RESHAPED (KQL depth, Workbooks)
```

Each topic folder follows the standard pattern:

```
topic-folder/
├── README.md
├── notes.md
├── cheat-sheet.md
├── practice-questions.md
├── hands-on-lab.md
└── code-examples/
    ├── example.cs
    └── example.py          # Where applicable
```

## Content Migration Map

### Migrated (minor updates)

| Current Location | New Location | Changes |
|---|---|---|
| `01-compute/01-containerized-solutions` (ACR) | `01-container-hosting/01-container-registry` | Add ACR tasks depth |
| `01-compute/03-azure-functions` | `05-backend-services/03-azure-functions` | Add managed identity trigger examples |
| `05-connect-consume/03-message-based-solutions` | `05-backend-services/01-service-bus` | Add dead-letter queue patterns |
| `03-azure-security/02-secure-solutions` (Key Vault) | `06-secrets-and-configuration/01-key-vault` | Add secret rotation, caching |
| `03-azure-security/02-secure-solutions` (App Config) | `06-secrets-and-configuration/02-app-configuration` | Expand feature flags, labels |

### Reshaped (significant rewrite)

| Current Location | New Location | Changes |
|---|---|---|
| `01-compute/01-containerized-solutions` (ACI + Container Apps) | `01-container-hosting/03-container-apps` | Drop ACI, add KEDA scalers, revision management, health probes |
| `01-compute/02-app-service-web-apps` | `01-container-hosting/02-app-service-containers` | Narrow to container deployment only |
| `02-azure-storage/01-cosmos-db` | `02-cosmos-db/01-cosmos-nosql-ai` | Reframe for AI workloads: vector capabilities, embedding storage |
| `05-connect-consume/02-event-based-solutions` (Event Grid) | `05-backend-services/02-event-grid` | Drop Event Hubs, add CloudEvents schema |
| `04-monitor-troubleshoot/01-application-insights` | `07-observability/02-logs-metrics-analysis` | Reframe around KQL depth, add Workbooks, alert rules |

### Split

| Current Location | Splits Into |
|---|---|
| `03-azure-security/01-authentication-authorization` | Key Vault/managed identity → `06-secrets-and-configuration/01-key-vault`; Graph + SAS → `archive/az-204/03-graph-and-sas` |

### New (full 5-file treatment)

| New Location | Language | Key Topics |
|---|---|---|
| `01-container-hosting/04-aks-deployment` | C# | Deployments, Services, namespaces, kubectl, YAML |
| `01-container-hosting/05-aks-configuration` | C# | ConfigMaps, Secrets, PersistentVolumes |
| `01-container-hosting/06-aks-monitoring` | C# | Container Insights, Prometheus, diagnostics |
| `03-postgresql-vector-search/01-postgresql-fundamentals` | Python | Azure DB for PostgreSQL, Entra auth, TLS, pooling |
| `03-postgresql-vector-search/02-pgvector-embeddings` | Python | pgvector, embedding generation, similarity search, distance metrics |
| `03-postgresql-vector-search/03-vector-search-optimization` | Python | Index types (IVFFlat, HNSW), scaling, RAG pipelines |
| `04-azure-managed-redis/01-redis-data-operations` | C# | Caching strategies, data types, TTL, connections |
| `04-azure-managed-redis/02-redis-event-messaging` | C# | Pub/sub, Redis Streams, consumer groups |
| `04-azure-managed-redis/03-redis-vector-storage` | Python | Vector indexes, HNSW/FLAT, similarity search |
| `07-observability/01-opentelemetry` | C# | Azure Monitor OTel Distro, custom spans/traces, exporters |

### Archived

| Current Location | Archive Location |
|---|---|
| `02-azure-storage/02-blob-storage` | `archive/az-204/02-blob-storage` |
| `05-connect-consume/01-api-management` | `archive/az-204/01-api-management` |
| Event Hubs from `05-connect-consume/02-event-based-solutions` | `archive/az-204/02-event-hubs` |
| Graph + SAS from `03-azure-security/01-auth` | `archive/az-204/03-graph-and-sas` |

## Gap Analysis Summary (AZ-204 vs AI-200)

| Category | AZ-204 | AI-200 | Status |
|---|---|---|---|
| Container Registry | Yes | Yes | Keep |
| Container Apps | Yes | Yes (deeper) | Expand |
| App Service | Yes (web apps) | Yes (containers only) | Narrow |
| Azure Functions | Yes | Yes | Keep |
| AKS | No | Yes (3 modules) | **NEW** |
| Cosmos DB | Yes | Yes (AI focus) | Reshape |
| PostgreSQL + pgvector | No | Yes (vector search, RAG) | **NEW** |
| Azure Managed Redis | No | Yes (cache, pub/sub, vectors) | **NEW** |
| Service Bus | Yes | Yes | Keep |
| Event Grid | Yes | Yes (CloudEvents) | Keep |
| Key Vault | Yes | Yes | Keep |
| App Configuration | Yes | Yes | Keep |
| OpenTelemetry | No | Yes | **NEW** |
| Application Insights/KQL | Yes | Yes (deeper) | Expand |
| Blob Storage | Yes | No | **Remove** |
| API Management | Yes | No | **Remove** |
| Event Hubs | Yes | No | **Remove** |
| Microsoft Graph / SAS | Yes | No | **Remove** |

## Article Structure

**File:** `docs/az204-to-ai200-transition.md`
**Length:** ~2,500-3,000 words
**Audience:** Developers who hold or were studying for AZ-204

### Outline

1. **The Big Picture** — Microsoft retiring 11 certs in 2026, replacing with AI-focused equivalents
2. **What Is AI-200?** — Full name, format, timeline (beta April 2026, GA July 2026), course structure
3. **The Gap Analysis** — Visual table: kept, expanded, new, dropped
4. **The Shift in Philosophy** — "Build CRUD apps" → "Build AI-powered apps"; vector DBs are the new blob storage; AKS joins the developer toolkit; OpenTelemetry replaces proprietary SDKs
5. **What This Means for Your Study Plan** — Advice segmented by: already hold AZ-204, currently studying, starting fresh
6. **Resources** — Links to repo, Microsoft Learn, AI-200T00 course, related certs

## Root README Redesign

- Title: "Azure AI Cloud Developer Associate (AI-200) Study Guide"
- Subtitle: "Formerly AZ-204 — restructured for AI-200 (beta April 2026, GA July 2026)"
- Exam info table with AI-200 details
- 7-phase study plan (8 weeks):

| Phase | Weeks | Learning Path | Topics |
|---|---|---|---|
| 1 | 1-2 | Container Hosting | ACR, App Service containers, Container Apps, AKS |
| 2 | 3 | Cosmos DB | Cosmos DB for NoSQL with AI focus |
| 3 | 4 | PostgreSQL | Fundamentals, pgvector, vector search optimization |
| 4 | 5 | Redis | Operations, event messaging, vector storage |
| 5 | 6 | Backend Services | Service Bus, Event Grid, Azure Functions |
| 6 | 7 | Secrets & Config | Key Vault, App Configuration |
| 7 | 8 | Observability & Review | OpenTelemetry, logs/metrics, full practice review |

- Domain table with links to each learning path section
- Archive note pointing to `archive/az-204/`
- Article link
- Updated resources (AI-200T00, Microsoft Learn paths, beta registration)

## Implementation Chunks

### Chunk 1: Foundation (structural changes + article)
- Archive removed topics to `archive/az-204/`
- Create new directory structure (all folders, all READMEs)
- Migrate existing content to new locations (move + minor updates)
- Write the transition article
- Rewrite root README
- **Deliverable:** Repo navigable as AI-200 guide; existing content works; new topics have READMEs

### Chunk 2: New content — Container Hosting (LP1)
- Full 5-file for AKS deployment, configuration, monitoring
- Expand Container Apps (KEDA, revisions, health probes)
- Narrow App Service to container focus

### Chunk 3: New content — Vector Databases (LP3 + LP4)
- Full 5-file for all 3 PostgreSQL/pgvector topics (Python)
- Full 5-file for all 3 Redis topics (C# + Python)

### Chunk 4: Reshaped content (LP2 + LP5 + LP7)
- Reshape Cosmos DB for AI/vector focus
- Update Event Grid (CloudEvents), Functions (managed identity), Service Bus (dead-letter)
- Create OpenTelemetry topic (full 5-file)
- Reshape App Insights into logs/metrics with Workbooks

### Chunk 5: Polish
- Expand Key Vault (rotation, caching)
- Expand App Configuration (feature flags, labels)
- Review all practice questions for AI-200 relevance
- Cross-reference all content for consistency

## Sources

- [Microsoft: AZ-204 retirement notice](https://learn.microsoft.com/en-us/credentials/certifications/azure-developer/)
- [Microsoft: AI-200T00 course](https://learn.microsoft.com/en-us/training/courses/ai-200t00)
- [Microsoft Tech Community: Certification refresh](https://techcommunity.microsoft.com/blog/skills-hub-blog/certifications-refresh-ai-focused-and-fundamentals-updates/4446638)
- [Microsoft Tech Community: AI job boom](https://techcommunity.microsoft.com/blog/skills-hub-blog/the-ai-job-boom-is-here-are-you-ready-to-showcase-your-skills/4494128)
- [Tutorials Dojo: AI-200 Study Guide](https://tutorialsdojo.com/ai-200-azure-cloud-developer-associate-study-guide/)
- [A Guide to Cloud: AI-200 Objectives](https://www.aguidetocloud.com/cert-tracker/ai-200/)
- [CertEmpire: AZ-204 vs AI-200](https://certempire.com/az-204-vs-ai-200/)
