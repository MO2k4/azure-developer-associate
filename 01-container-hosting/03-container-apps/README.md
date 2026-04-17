# Azure Container Apps

## Learning Path 1: Container Hosting

### Overview

Azure Container Apps is a serverless container platform built on Kubernetes (KEDA, Envoy, Dapr). It provides event-driven scaling, ingress management, and microservice communication without direct Kubernetes API access.

### AI-200 Relevance

Container Apps is a primary deployment target for AI applications that need event-driven scaling (e.g., scaling based on queue depth for AI inference requests) and Dapr integration for microservice communication.

### Learning Objectives

1. Create and manage Container Apps environments
2. Configure scaling rules (HTTP, event-driven, CPU/memory)
3. Implement revision management and traffic splitting
4. Use Dapr for service-to-service communication
5. Configure ingress, secrets, and authentication

### Study Materials

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Container Apps study notes (includes ACR and ACI -- to be narrowed in Chunk 2) |
| [code-examples/container-apps.cs](code-examples/container-apps.cs) | Container Apps SDK examples |
| [practice-questions.md](practice-questions.md) | Practice questions |
| [hands-on-lab.md](hands-on-lab.md) | Lab exercises |
| [cheat-sheet.md](cheat-sheet.md) | Quick reference |

### Microsoft Learn

- [Implement Azure Container Apps](https://learn.microsoft.com/en-us/training/modules/implement-azure-container-apps/)
