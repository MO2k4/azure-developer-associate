# Develop Event-Based Solutions

## Domain 5: Connect to and Consume Azure Services (20-25%)

### Overview

This module covers event-based architectures in Azure, focusing on **Azure Event Grid** and **Azure Event Hubs** -- two foundational services for building reactive, loosely coupled, and scalable applications. Understanding when and how to use each service is critical for the AZ-204 exam.

### Learning Objectives

After completing this module, you should be able to:

- Differentiate between events and messages, and choose the appropriate Azure service
- Create and configure Azure Event Grid custom topics and system topics
- Implement event subscriptions with filtering (event type, subject, advanced)
- Handle event delivery, retry policies, and dead-lettering
- Secure Event Grid endpoints using webhook validation, SAS tokens, and Microsoft Entra ID
- Publish and consume events using the EventGridPublisherClient SDK
- Create and configure Azure Event Hubs namespaces, event hubs, and consumer groups
- Send and receive events using the Event Hubs SDK (EventHubProducerClient, EventHubConsumerClient)
- Implement reliable event processing with EventProcessorClient and checkpointing
- Configure Event Hubs Capture to Azure Blob Storage or Data Lake
- Choose appropriate partitioning strategies and throughput scaling options

### Exam Relevance

This topic typically accounts for several questions on the AZ-204 exam. Key areas include:

- SDK usage patterns (which client class to use for which operation)
- Event Grid filtering and schema differences (EventGridEvent vs CloudEvents)
- Event Hubs partitioning, consumer groups, and checkpointing
- Choosing between Event Grid, Event Hubs, and Service Bus
- Event delivery guarantees and retry behavior

### Microsoft Learn Modules

- [Explore Azure Event Grid](https://learn.microsoft.com/en-us/training/modules/azure-event-grid/)
- [Explore Azure Event Hubs](https://learn.microsoft.com/en-us/training/modules/azure-event-hubs/)

### Additional References

- [Azure Event Grid documentation](https://learn.microsoft.com/en-us/azure/event-grid/overview)
- [Azure Event Hubs documentation](https://learn.microsoft.com/en-us/azure/event-hubs/event-hubs-about)
- [Choose between Azure messaging services](https://learn.microsoft.com/en-us/azure/event-grid/compare-messaging-services)

### Study Materials in This Module

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes for Event Grid and Event Hubs |
| [code-examples/event-grid.cs](code-examples/event-grid.cs) | C# code examples for Event Grid operations |
| [code-examples/event-hubs.cs](code-examples/event-hubs.cs) | C# code examples for Event Hubs operations |
| [practice-questions.md](practice-questions.md) | 15 practice exam questions with detailed answers |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step lab exercises |
| [cheat-sheet.md](cheat-sheet.md) | Quick-reference card for exam day review |
