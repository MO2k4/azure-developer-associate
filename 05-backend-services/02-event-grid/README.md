# Azure Event Grid

## Learning Path 5: Backend Services

### Overview

Azure Event Grid is a fully managed event routing service using a publish-subscribe model. It enables reactive, event-driven architectures by routing events from Azure services and custom applications to handlers.

### AI-200 Relevance

Event Grid is used to trigger AI workflows in response to Azure resource events -- for example, triggering an Azure Function to process a document when it is uploaded to Blob Storage, or reacting to Cosmos DB change feed events.

### Learning Objectives

1. Understand Event Grid concepts (topics, subscriptions, handlers)
2. Implement event filtering (type, subject, advanced)
3. Configure retry policies and dead-lettering
4. Secure Event Grid with webhook validation and authentication
5. Work with both EventGridEvent and CloudEvents schemas

### Study Materials

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Event Grid study notes |
| [code-examples/event-grid.cs](code-examples/event-grid.cs) | Event Grid SDK examples |
| [practice-questions.md](practice-questions.md) | Practice questions |
| [hands-on-lab.md](hands-on-lab.md) | Lab exercises |
| [cheat-sheet.md](cheat-sheet.md) | Quick reference |

### Microsoft Learn

- [Explore Azure Event Grid](https://learn.microsoft.com/en-us/training/modules/azure-event-grid/)
