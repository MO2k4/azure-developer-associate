# AKS Deployment

## Learning Path 1: Container Hosting

### Overview

This module covers deploying applications to Azure Kubernetes Service (AKS). You will learn how to create AKS clusters, deploy applications using kubectl and YAML manifests, integrate with Azure Container Registry, configure Services for networking, use namespaces for logical isolation, and scale workloads with HPA and cluster autoscaler.

### Learning Objectives

After completing this module, you should be able to:

- Create and configure an AKS cluster using Azure CLI
- Connect to an AKS cluster and use kubectl for deployments
- Deploy applications using Deployments, Services, and YAML manifests
- Integrate AKS with Azure Container Registry for image pulling
- Use namespaces for logical isolation of workloads
- Configure scaling with Horizontal Pod Autoscaler and cluster autoscaler
- Perform rolling updates and rollbacks
- Choose the appropriate Kubernetes network plugin

### Exam Relevance

This topic falls under **Learning Path 1: Container Hosting**. Expect questions covering:

- AKS cluster creation options (network plugins, identity, node pools)
- ACR-to-AKS integration (`--attach-acr` vs image pull secrets)
- Kubernetes objects (Deployments, Services, namespaces)
- Scaling strategies (HPA, cluster autoscaler, manual)
- Rolling updates and rollbacks with kubectl

### Study Materials

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes on AKS deployment |
| [cheat-sheet.md](cheat-sheet.md) | CLI commands, defaults, and exam tips |
| [practice-questions.md](practice-questions.md) | 10 exam-style practice questions with explanations |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step labs for cluster creation, deployment, and scaling |
| [code-examples/aks-deployment.cs](code-examples/aks-deployment.cs) | C# SDK examples for AKS management |
