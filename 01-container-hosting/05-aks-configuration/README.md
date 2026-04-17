# AKS Configuration

## Learning Path 1: Container Hosting

### Overview

This module covers configuring workloads in Azure Kubernetes Service. You will learn how to manage application configuration with ConfigMaps and Secrets, provision persistent storage with PVCs and StorageClasses, set resource limits and quotas, manage node pools, and use taints and tolerations for workload isolation.

### Learning Objectives

After completing this module, you should be able to:

- Create and consume ConfigMaps for non-sensitive application configuration
- Create and consume Secrets for sensitive data
- Integrate Azure Key Vault with AKS using the Secrets Store CSI Driver
- Provision persistent storage using PVCs with Azure Disk and Azure Files
- Configure resource requests, limits, quotas, and limit ranges
- Manage node pools (system vs user, labels, taints)
- Use taints and tolerations for workload isolation

### Exam Relevance

This topic falls under **Learning Path 1: Container Hosting**. Expect questions covering:

- ConfigMap vs Secret usage and when to use each
- Storage access modes (RWO vs RWX) and when to choose Azure Disk vs Azure Files
- Resource management (requests vs limits, OOMKill behavior)
- Taints, tolerations, and node selectors for workload scheduling
- Key Vault integration for secret management

### Study Materials

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes on AKS configuration |
| [cheat-sheet.md](cheat-sheet.md) | CLI commands, defaults, and exam tips |
| [practice-questions.md](practice-questions.md) | 10 exam-style practice questions with explanations |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step labs for ConfigMaps, storage, and node pools |
| [code-examples/aks-configuration.cs](code-examples/aks-configuration.cs) | C# SDK examples for AKS configuration |
