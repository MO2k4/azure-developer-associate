# Cosmos DB for NoSQL with AI Focus

## Overview

Azure Cosmos DB for NoSQL is the backbone data store for AI-powered applications on Azure. This topic covers Cosmos DB fundamentals through the lens of building intelligent applications --- vector search for retrieval-augmented generation (RAG), embedding storage patterns, and AI agent memory, alongside the foundational partitioning, consistency, and SDK knowledge required for the AI-200 exam.

## Learning Objectives

After completing this topic, you will be able to:

- Configure Cosmos DB containers with vector indexing policies for embedding storage
- Choose the correct vector search algorithm (flat, quantizedFlat, diskANN) based on dataset size and latency requirements
- Design partition key strategies for AI workloads (multi-tenant RAG, agent memory)
- Select appropriate consistency levels for AI-assisted read/write patterns
- Use the .NET SDK v3 to perform vector similarity searches and CRUD operations
- Implement change feed patterns to keep vector indexes synchronized
- Estimate RU costs for vector search operations versus point reads

## Exam Relevance (AI-200)

- **High weight** --- Cosmos DB is a primary data store topic across multiple exam objectives
- Expect questions on vector indexing policy configuration, DiskANN vs flat index trade-offs, consistency levels for AI workloads, and partition key design for multi-tenant RAG scenarios
- SDK operations (point reads, queries, vector search) appear in code-based questions

## Prerequisites

- Azure subscription with Cosmos DB for NoSQL provisioned
- .NET 8 SDK installed
- Familiarity with embeddings and vector similarity concepts

## Files in This Topic

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes covering Cosmos DB for AI workloads |
| [cheat-sheet.md](cheat-sheet.md) | CLI commands, configuration defaults, vector indexing quick reference |
| [practice-questions.md](practice-questions.md) | 10 multiple-choice questions with detailed explanations |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step labs for vector search and embedding storage |
| [code-examples/](code-examples/) | C# examples for vector operations and SDK patterns |
