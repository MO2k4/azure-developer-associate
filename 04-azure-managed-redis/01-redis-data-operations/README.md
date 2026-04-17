# Redis Data Operations

## Learning Path 4: Azure Managed Redis

### Overview

This module covers Redis data operations — the core data types, commands, and patterns you need to work with Azure Managed Redis. You must understand how to connect with StackExchange.Redis, manipulate strings, hashes, lists, sets, and sorted sets, configure TTL and eviction policies, and implement caching patterns like cache-aside and write-through.

### Learning Objectives

After completing this module, you should be able to:

- Connect to Azure Managed Redis using StackExchange.Redis with TLS
- Work with all five core Redis data types (strings, hashes, lists, sets, sorted sets)
- Set TTL policies and understand eviction strategies
- Implement cache-aside, write-through, and write-behind patterns
- Configure persistence (RDB and AOF) and understand data durability trade-offs
- Authenticate using Microsoft Entra ID with managed identity

### Exam Relevance

This topic falls under **"Develop for Azure caching and messaging solutions"** within the AI-200 data tier. Expect 3-5 questions covering:

- Data type selection for given scenarios (hash vs string, sorted set vs list)
- TTL and eviction policy behavior
- StackExchange.Redis connection patterns and multiplexing
- Persistence modes (RDB vs AOF) and when each applies
- Cache-aside pattern implementation in C#

### Microsoft Learn Resources

| Resource | Link |
|----------|------|
| Azure Cache for Redis overview | https://learn.microsoft.com/en-us/azure/azure-cache-for-redis/cache-overview |
| Develop for Azure Cache for Redis | https://learn.microsoft.com/en-us/training/modules/develop-for-azure-cache-for-redis/ |
| Best practices for Azure Cache for Redis | https://learn.microsoft.com/en-us/azure/azure-cache-for-redis/cache-best-practices |
| StackExchange.Redis documentation | https://stackexchange.github.io/StackExchange.Redis/ |

### Study Materials in This Module

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes for Redis data types, persistence, and eviction |
| [cheat-sheet.md](cheat-sheet.md) | Redis CLI commands, StackExchange.Redis snippets, defaults, gotchas |
| [practice-questions.md](practice-questions.md) | 10 exam-style practice questions with explanations |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step labs: provision, connect, CRUD with C# |
| [code-examples/](code-examples/) | C# StackExchange.Redis examples |
