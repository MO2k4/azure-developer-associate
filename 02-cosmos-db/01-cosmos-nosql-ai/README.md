# Cosmos DB NoSQL for AI

## Learning Path 2: Cosmos DB

> **Note:** This content is migrated from the AZ-204 study guide. It will be expanded with vector search and AI integration patterns in a later chunk.

## Overview

Azure Cosmos DB is Microsoft's globally distributed, multi-model database service designed for mission-critical applications. For the AZ-204 exam, you must understand how to design and implement data solutions using Cosmos DB, including selecting appropriate APIs, configuring consistency levels, managing partitioning strategies, and performing SDK operations.

## Learning Objectives

After studying this topic, you should be able to:

- Identify the appropriate API and consistency level for a solution
- Implement partitioning schemes and understand their performance implications
- Perform CRUD and query operations using the .NET SDK
- Implement change feed processing for event-driven architectures
- Write and execute server-side programming (stored procedures, triggers, UDFs)
- Configure indexing policies to optimize query performance and RU consumption
- Understand request unit (RU) billing and throughput provisioning models
- Configure conflict resolution for multi-region writes

## Exam Weight and Focus Areas

This sub-topic typically represents a significant portion of the Azure Storage domain. Expect questions on:

- **Consistency levels** -- knowing the five levels and their trade-offs is heavily tested
- **Partition key selection** -- scenario-based questions on choosing optimal keys
- **SDK operations** -- code-based questions on CosmosClient usage, point reads, and queries
- **Change feed** -- understanding push vs pull models and use cases
- **Request Units** -- understanding what affects RU cost

## Study Materials in This Folder

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes covering all Cosmos DB topics |
| [code-examples/cosmos-crud.cs](code-examples/cosmos-crud.cs) | C# CRUD operations with the .NET SDK |
| [code-examples/cosmos-advanced.cs](code-examples/cosmos-advanced.cs) | Advanced SDK patterns (change feed, batch, consistency) |
| [code-examples/cosmos-stored-procs.js](code-examples/cosmos-stored-procs.js) | JavaScript stored procedures |
| [practice-questions.md](practice-questions.md) | 15 exam-style questions with detailed answers |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step lab exercises |
| [cheat-sheet.md](cheat-sheet.md) | Quick-reference card for exam day review |

## Microsoft Learn Modules

### Explore Azure Cosmos DB
- [Introduction to Azure Cosmos DB](https://learn.microsoft.com/en-us/training/modules/explore-azure-cosmos-db/)
  - Identify the key benefits of Azure Cosmos DB
  - Describe the elements in an Azure Cosmos DB account and how they are organized
  - Explain the different consistency levels and choose the correct one for your project
  - Explore the APIs supported in Azure Cosmos DB and choose the appropriate API for your solution
  - Describe how request units impact costs
  - Create Azure Cosmos DB resources by using the Azure portal

### Work with Azure Cosmos DB
- [Work with Azure Cosmos DB](https://learn.microsoft.com/en-us/training/modules/work-with-cosmos-db/)
  - Identify classes and methods used to create resources
  - Create resources by using the Azure Cosmos DB .NET v3 SDK
  - Write stored procedures, triggers, and user-defined functions by using JavaScript

## Additional Resources

- [Azure Cosmos DB Documentation](https://learn.microsoft.com/en-us/azure/cosmos-db/)
- [Azure Cosmos DB .NET SDK v3 Reference](https://learn.microsoft.com/en-us/dotnet/api/microsoft.azure.cosmos)
- [Cosmos DB Capacity Calculator](https://cosmos.azure.com/capacitycalculator/)
- [Azure Cosmos DB Emulator](https://learn.microsoft.com/en-us/azure/cosmos-db/local-emulator) -- for local development and testing
