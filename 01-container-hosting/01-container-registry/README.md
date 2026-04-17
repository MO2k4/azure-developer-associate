# Azure Container Registry (ACR)

## Learning Path 1: Container Hosting

### Overview

Azure Container Registry is a managed Docker registry for storing and managing container images. ACR Tasks provide cloud-based image building without local Docker installations.

### AI-200 Relevance

ACR is the foundation for all container-based AI workloads. Every Container Apps, AKS, and App Service container deployment pulls images from ACR.

### Learning Objectives

1. Understand ACR service tiers and feature differences
2. Build images using ACR Tasks (quick tasks, triggered tasks, multi-step tasks)
3. Configure authentication methods for different scenarios
4. Implement geo-replication for multi-region deployments

### Study Materials

| File | Description |
|------|-------------|
| [notes.md](notes.md) | ACR study notes (includes ACI and Container Apps -- to be narrowed in Chunk 2) |
| [code-examples/acr-tasks.cs](code-examples/acr-tasks.cs) | ACR SDK examples |
| [practice-questions.md](practice-questions.md) | Practice questions |
| [hands-on-lab.md](hands-on-lab.md) | Lab exercises |
| [cheat-sheet.md](cheat-sheet.md) | Quick reference |

### Microsoft Learn

- [Manage container images in Azure Container Registry](https://learn.microsoft.com/en-us/training/modules/publish-container-image-to-azure-container-registry/)
