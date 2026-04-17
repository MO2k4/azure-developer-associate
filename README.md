# Azure AI Cloud Developer Associate (AI-200) Study Guide

**Formerly AZ-204 -- restructured for AI-200 (beta April 2026, GA July 2026)**

Comprehensive study guide for the **Microsoft Certified: Azure AI Cloud Developer Associate** certification exam.

| Detail | Value |
|--------|-------|
| **Exam** | AI-200 |
| **Full Name** | Azure AI Cloud Developer Associate |
| **Replaces** | AZ-204 (retiring August 31, 2026) |
| **Level** | Intermediate |
| **Duration** | 100 minutes |
| **Format** | Multiple choice, case studies, scenario-based |
| **Beta** | April 2026 |
| **GA** | July 2026 (estimated) |
| **Course** | AI-200T00 |

## Study Plan (8 Weeks)

| Week | Learning Path | Focus |
|------|--------------|-------|
| 1 | [Container Hosting](01-container-hosting/) | ACR, App Service containers, Container Apps |
| 2 | [Container Hosting](01-container-hosting/) | AKS deployment, configuration, monitoring |
| 3 | [Cosmos DB](02-cosmos-db/) + [PostgreSQL](03-postgresql-vector-search/) | NoSQL + vector search with pgvector |
| 4 | [Azure Managed Redis](04-azure-managed-redis/) | Data operations, messaging, vector storage |
| 5 | [Backend Services](05-backend-services/) | Functions, Service Bus, Event Grid |
| 6 | [Secrets & Configuration](06-secrets-and-configuration/) | Key Vault, managed identities, App Configuration |
| 7 | [Observability](07-observability/) | OpenTelemetry, Azure Monitor, KQL |
| 8 | Review | Practice exams, hands-on labs, cheat sheets |

## Learning Paths

| # | Learning Path | Topics | Status |
|---|--------------|--------|--------|
| 1 | [Container Hosting](01-container-hosting/) | ACR, App Service Containers, Container Apps, AKS (x3) | Migrated + Placeholders |
| 2 | [Cosmos DB](02-cosmos-db/) | Cosmos DB NoSQL with vector search | Migrated (reshape pending) |
| 3 | [PostgreSQL Vector Search](03-postgresql-vector-search/) | Flexible Server, pgvector, HNSW indexes | Placeholder |
| 4 | [Azure Managed Redis](04-azure-managed-redis/) | Data operations, pub/sub, vector storage | Placeholder |
| 5 | [Backend Services](05-backend-services/) | Service Bus, Event Grid, Azure Functions | Migrated |
| 6 | [Secrets & Configuration](06-secrets-and-configuration/) | Key Vault, managed identities, App Configuration | Migrated |
| 7 | [Observability](07-observability/) | OpenTelemetry, logs/metrics analysis | Placeholder + Migrated |

## Topic File Structure

Each topic directory contains:

| File | Purpose |
|------|---------|
| `README.md` | Overview, learning objectives, AI-200 relevance |
| `notes.md` | Comprehensive study notes |
| `code-examples/` | Practical code snippets |
| `practice-questions.md` | Self-assessment questions with answers |
| `hands-on-lab.md` | Step-by-step lab exercises |
| `cheat-sheet.md` | Quick-reference for exam review |

## AZ-204 Archive

Topics removed from AI-200 are preserved in [`archive/az-204/`](archive/az-204/) for reference:
- API Management
- Blob Storage
- Event Hubs
- Microsoft Graph, SAS, and MSAL

See the [AZ-204 to AI-200 transition article](docs/az204-to-ai200-transition.md) for a detailed analysis of what changed and why.

## Official Resources

- [AI-200 Exam Page](https://learn.microsoft.com/en-us/credentials/certifications/) (available when beta opens)
- [AI-200T00 Training Course](https://learn.microsoft.com/en-us/training/) (available when beta opens)
- [Microsoft Learn Paths](https://learn.microsoft.com/en-us/credentials/certifications/)
- [Azure Documentation](https://learn.microsoft.com/en-us/azure/)

## Prerequisites

- At least 2 years of programming experience
- Proficiency with Azure SDKs, Azure CLI, and containerized applications
- Understanding of cloud concepts (AZ-900 recommended)
- Familiarity with AI concepts (embeddings, vector search, RAG patterns)
