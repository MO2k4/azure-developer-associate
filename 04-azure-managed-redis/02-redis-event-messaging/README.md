# Redis Event Messaging

## Learning Path 4: Azure Managed Redis

### Overview

This module covers real-time messaging patterns with Redis — pub/sub for fire-and-forget broadcasting and Streams for durable, replayable event logs with consumer groups. You must understand the delivery guarantees of each model, how consumer groups distribute work, message acknowledgment semantics, and how to implement producer/consumer patterns in C# with StackExchange.Redis.

### Learning Objectives

After completing this module, you should be able to:

- Compare Redis Pub/Sub and Streams and choose the right model for a given scenario
- Publish and subscribe to channels using StackExchange.Redis
- Produce and consume messages from Redis Streams
- Create and manage consumer groups with XGROUP, XREADGROUP, and XACK
- Implement at-least-once delivery with idempotent message processing
- Handle pending messages, claim abandoned work, and trim streams
- Integrate Redis messaging with Azure Functions and background services

### Exam Relevance

This topic falls under **"Develop for Azure caching and messaging solutions"** within the AI-200 data tier. Expect 2-4 questions covering:

- Pub/Sub vs Streams: when to use each pattern
- Consumer group semantics (XREADGROUP, XACK, pending entries)
- Delivery guarantee differences (at-most-once vs at-least-once)
- Stream trimming strategies (MAXLEN, MINID)
- C# implementation patterns with StackExchange.Redis

### Microsoft Learn Resources

| Resource | Link |
|----------|------|
| Azure Cache for Redis overview | https://learn.microsoft.com/en-us/azure/azure-cache-for-redis/cache-overview |
| Redis Streams introduction | https://redis.io/docs/data-types/streams/ |
| Redis Pub/Sub documentation | https://redis.io/docs/interact/pubsub/ |
| StackExchange.Redis documentation | https://stackexchange.github.io/StackExchange.Redis/ |

### Study Materials in This Module

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes for pub/sub, Streams, consumer groups, and delivery semantics |
| [cheat-sheet.md](cheat-sheet.md) | Redis CLI commands, C# snippets, defaults, and gotchas for messaging |
| [practice-questions.md](practice-questions.md) | 10 exam-style practice questions with explanations |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step labs: pub/sub messaging and Streams with consumer groups in C# |
| [code-examples/](code-examples/) | C# StackExchange.Redis messaging examples |
