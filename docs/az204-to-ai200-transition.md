# From AZ-204 to AI-200: What Changed and Why

The Azure Developer Associate certification is getting a major overhaul. Here is what you need to know about the transition from AZ-204 to AI-200, what it means for your study plan, and how to make the most of your existing knowledge.

## The Big Picture

In early 2026, Microsoft announced the retirement of 11 Azure certifications, including the AZ-204: Developing Solutions for Microsoft Azure exam. The retirement date is **August 31, 2026**. In its place, Microsoft is introducing the **AI-200: Azure AI Cloud Developer Associate** certification.

This is not a simple rename. The AI-200 reflects a fundamental shift in what Microsoft believes an Azure developer needs to know. The message is clear: cloud development and AI development are converging, and the certification landscape is evolving to match.

The AZ-204 served developers well for years, testing skills in building CRUD-oriented cloud applications -- web apps, storage, messaging, monitoring. The AI-200 keeps many of those foundations but layers on the tools and patterns needed to build AI-powered applications: vector databases, container orchestration, vendor-neutral observability, and managed caching with AI capabilities.

## What Is AI-200?

**Full name:** AI-200: Azure AI Cloud Developer Associate

**Format:** The exam follows the same format as AZ-204 -- multiple choice, case studies, and scenario-based questions. Expect approximately 40-60 questions in a 100-minute window with a passing score around 700/1000 (Microsoft has not confirmed whether the scoring threshold changes).

**Timeline:**
- **Beta exam:** April 2026
- **General availability:** July 2026 (estimated)
- **AZ-204 retirement:** August 31, 2026

**Course:** The AI-200T00 instructor-led training course maps to seven learning paths that define the exam's scope.

The seven learning paths are:

1. **Container Hosting** -- ACR, App Service containers, Container Apps, AKS (deployment, configuration, monitoring)
2. **Cosmos DB** -- NoSQL API with vector search and AI integration
3. **PostgreSQL Vector Search** -- pgvector, HNSW indexes, hybrid search
4. **Azure Managed Redis** -- Data operations, event messaging, vector storage
5. **Backend Services** -- Service Bus, Event Grid, Azure Functions
6. **Secrets and Configuration** -- Key Vault, managed identities, App Configuration
7. **Observability** -- OpenTelemetry, Azure Monitor logs and metrics

## The Gap Analysis

Here is a visual breakdown of how AZ-204 topics map to AI-200:

| AZ-204 Topic | AI-200 Status | Details |
|-------------|---------------|---------|
| Azure Container Registry | **Kept** | Expanded with ACR Tasks depth |
| Azure Container Instances | **Dropped** | ACI is not in AI-200 scope |
| Azure Container Apps | **Kept + Expanded** | Deeper coverage of KEDA, Dapr, revisions |
| App Service Web Apps | **Narrowed** | Container deployment only (not code-based) |
| Azure Functions | **Kept** | Triggers, bindings, durable functions |
| Cosmos DB (NoSQL) | **Kept + Expanded** | Vector search added |
| Blob Storage | **Dropped** | Blob SDK is not tested |
| MSAL / Identity Platform | **Dropped** | Not in AI-200 scope |
| Microsoft Graph | **Dropped** | Not in AI-200 scope |
| Shared Access Signatures | **Dropped** | Not in AI-200 scope |
| Key Vault | **Kept** | Secrets, keys, managed identities |
| App Configuration | **Kept** | Feature flags, sentinel keys |
| Managed Identities | **Kept** | Extended to AKS workload identity |
| Application Insights | **Reshaped** | Replaced by OpenTelemetry + Azure Monitor |
| API Management | **Dropped** | Not in AI-200 scope |
| Event Grid | **Kept** | Event routing for AI workflows |
| Event Hubs | **Dropped** | Not in AI-200 scope |
| Service Bus | **Kept** | Messaging for AI workflows |
| AKS | **New** | Three modules: deployment, configuration, monitoring |
| PostgreSQL + pgvector | **New** | Vector search, embeddings, HNSW indexes |
| Azure Managed Redis | **New** | Data ops, pub/sub, vector storage |
| OpenTelemetry | **New** | Vendor-neutral instrumentation |

**Summary:** Of the original AZ-204 topics, roughly 60% carry forward (some expanded, some narrowed). About 25% are dropped entirely. And about 30% of AI-200 content is brand new.

## The Shift in Philosophy

The difference between AZ-204 and AI-200 is not just a list of topics added and removed. It represents a change in what "Azure developer" means.

**AZ-204 developer:** "Build and deploy cloud-native applications using Azure PaaS services."

**AI-200 developer:** "Build and deploy AI-powered cloud applications using Azure's AI and data infrastructure."

Here are the three biggest philosophical shifts:

### Vector databases are the new blob storage

AZ-204 tested Blob Storage SDK operations extensively -- tiers, lifecycle policies, SAS tokens. AI-200 replaces this with vector databases. You need to know how to store embeddings in Cosmos DB, PostgreSQL (pgvector), and Redis, and how to query them for similarity search. This is the storage primitive for RAG (Retrieval-Augmented Generation) patterns, which power the majority of enterprise AI applications.

### AKS joins the developer toolkit

AZ-204 kept developers at the Container Apps level -- serverless containers with no Kubernetes API exposure. AI-200 adds three full modules on AKS: deployment, configuration, and monitoring. The reason is practical: AI workloads often need GPU node pools, custom operators, or fine-grained resource control that Container Apps cannot provide. AKS is no longer just an infrastructure engineer's concern.

### OpenTelemetry replaces proprietary SDKs

AZ-204 taught the Application Insights SDK -- a Microsoft-specific instrumentation library. AI-200 replaces this with OpenTelemetry, the CNCF-backed open standard for distributed tracing, metrics, and logs. Azure Monitor still serves as the analysis backend, but the instrumentation layer is now vendor-neutral. This reflects the broader industry trend toward open standards and multi-cloud portability.

## What This Means for Your Study Plan

### If you already hold AZ-204

Good news: roughly 60% of your knowledge carries forward. Your understanding of Azure Functions, Service Bus, Event Grid, Key Vault, App Configuration, managed identities, Container Apps, and Cosmos DB basics all still apply.

**Your gap areas are:**
1. **AKS** (three modules) -- If you have not worked with Kubernetes, this is your biggest investment. Start with cluster creation and kubectl basics.
2. **PostgreSQL + pgvector** -- Learn the pgvector extension, HNSW indexes, and how to integrate with Azure OpenAI for embedding generation.
3. **Azure Managed Redis** -- If you used Azure Cache for Redis, the fundamentals carry over. Add vector storage and Streams.
4. **OpenTelemetry** -- Replace your Application Insights SDK knowledge with OTel concepts. The Azure Monitor exporter bridges the two worlds.

**Recommended timeline:** 3-4 weeks of focused study on the new topics, plus 1 week of review on carried-over topics.

### If you are currently studying for AZ-204

You have a decision to make. AZ-204 retires August 31, 2026. If you can pass it before then, the certification remains valid for its renewal cycle. If you are early in your studies, consider pivoting to AI-200 directly -- you will avoid studying topics that are about to become irrelevant (Blob Storage SDK, MSAL, Microsoft Graph, API Management, Event Hubs).

**If pivoting to AI-200:** Skip the dropped topics. Focus your remaining AZ-204 study time on the topics that carry forward (functions, messaging, secrets, containers, Cosmos DB). Then add the new AI-200 topics.

### If you are starting fresh

Start with AI-200 directly. There is no reason to study AZ-204 material at this point. Use the AI-200T00 course structure and this study guide as your foundation.

**Recommended 8-week study plan:**

| Week | Focus |
|------|-------|
| 1 | Container Registry + Container Apps basics |
| 2 | AKS deployment and configuration |
| 3 | Cosmos DB + PostgreSQL vector search |
| 4 | Azure Managed Redis |
| 5 | Backend services (Functions, Service Bus, Event Grid) |
| 6 | Secrets, configuration, managed identities |
| 7 | OpenTelemetry + Azure Monitor |
| 8 | Review, practice exams, hands-on labs |

## Resources

- **This study guide:** The repository you are reading is being restructured for AI-200 across five update chunks. Existing AZ-204 content that carries forward is already in place; new topics are being filled in progressively.
- **AI-200T00 course:** The official Microsoft instructor-led training course, available through Microsoft Learn and authorized training partners.
- **Microsoft Learn paths:** Free, self-paced learning paths aligned to each AI-200 domain will be published alongside the beta exam.
- **Beta exam registration:** Available through [Microsoft Learn](https://learn.microsoft.com/en-us/credentials/certifications/) once the beta opens in April 2026.
- **Archive:** Topics removed from AI-200 are preserved in this repo's [archive/az-204/](../archive/az-204/) directory if you need them for AZ-204 preparation before its retirement.
