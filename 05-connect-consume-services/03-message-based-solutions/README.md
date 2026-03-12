# Develop Message-Based Solutions

## AZ-204 Exam Domain
**Domain 5: Connect to and Consume Azure Services (20-25%)**

## Overview

This module covers developing solutions that use Azure messaging services to enable reliable, asynchronous communication between application components. The two primary messaging services tested on the AZ-204 exam are **Azure Service Bus** and **Azure Queue Storage**.

Message-based architectures decouple producers from consumers, enabling applications to scale independently, handle load spikes gracefully, and recover from transient failures without data loss.

## Learning Objectives

After completing this module, you should be able to:

- Explain the difference between messages and events
- Choose between Azure Service Bus and Azure Queue Storage based on scenario requirements
- Create and manage Service Bus queues, topics, and subscriptions
- Send and receive messages using the Azure.Messaging.ServiceBus SDK
- Implement message sessions, dead-lettering, and scheduled delivery
- Configure subscription filters (SQL, Boolean, Correlation) on Service Bus topics
- Create and manage Azure Queue Storage queues
- Send, receive, peek, update, and delete messages using Azure.Storage.Queues SDK
- Handle poison messages in both services
- Compare PeekLock and ReceiveAndDelete receive modes

## Exam Relevance

This topic typically appears in 2-4 questions on the AZ-204 exam. Common question patterns include:

- Choosing between Service Bus and Queue Storage for a given scenario
- Configuring Service Bus features (sessions, dead-lettering, duplicate detection)
- Writing or identifying correct SDK code for sending/receiving messages
- Selecting the appropriate receive mode (PeekLock vs ReceiveAndDelete)
- Configuring topic subscription filters

## Microsoft Learn Reference

- [Discover Azure message queues](https://learn.microsoft.com/en-us/training/modules/discover-azure-message-queue/)

## Study Materials in This Module

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes |
| [code-examples/service-bus.cs](code-examples/service-bus.cs) | C# Service Bus SDK examples |
| [code-examples/queue-storage.cs](code-examples/queue-storage.cs) | C# Queue Storage SDK examples |
| [practice-questions.md](practice-questions.md) | 15 exam-style practice questions |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step lab exercises |
| [cheat-sheet.md](cheat-sheet.md) | Quick reference and exam gotchas |
