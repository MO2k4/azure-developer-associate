# Implement Containerized Solutions

## Domain 1: Develop Azure Compute Solutions (25-30%)

### Overview

This module covers the three primary Azure container services tested on the AZ-204 exam: Azure Container Registry (ACR), Azure Container Instances (ACI), and Azure Container Apps. You must understand when to use each service, how to configure them, and how to interact with them programmatically using the Azure SDK and Azure CLI.

### Learning Objectives

After completing this module, you should be able to:

- Create and manage container images in Azure Container Registry
- Configure ACR Tasks for automated image building
- Deploy and run containers using Azure Container Instances
- Configure container groups, volumes, and restart policies in ACI
- Create and manage Azure Container Apps environments
- Configure scaling rules, revisions, and ingress for Container Apps
- Choose the appropriate container service for a given scenario

### Exam Relevance

This topic falls under **"Implement containerized solutions"** within Domain 1. Expect 3-5 questions covering:

- ACR tier differences and authentication methods
- ACI deployment options (YAML vs ARM), container groups, and volume mounts
- Container Apps scaling, revisions, Dapr integration, and ingress
- Scenario-based questions asking you to select the right container service

### Microsoft Learn Modules

| Module | Link |
|--------|------|
| Manage container images in Azure Container Registry | https://learn.microsoft.com/en-us/training/modules/publish-container-image-to-azure-container-registry/ |
| Run container images in Azure Container Instances | https://learn.microsoft.com/en-us/training/modules/create-run-container-images-azure-container-instances/ |
| Implement Azure Container Apps | https://learn.microsoft.com/en-us/training/modules/implement-azure-container-apps/ |

### Study Materials in This Module

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes for all three services |
| [code-examples/acr-tasks.cs](code-examples/acr-tasks.cs) | C# SDK examples for ACR operations |
| [code-examples/aci-deploy.cs](code-examples/aci-deploy.cs) | C# SDK examples for ACI deployment |
| [code-examples/container-apps.cs](code-examples/container-apps.cs) | C# SDK examples for Container Apps |
| [practice-questions.md](practice-questions.md) | 15 exam-style practice questions with explanations |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step CLI lab exercises |
| [cheat-sheet.md](cheat-sheet.md) | Quick reference for commands, tips, and comparisons |
