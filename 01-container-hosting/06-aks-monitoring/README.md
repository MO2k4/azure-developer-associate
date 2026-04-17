# AKS Monitoring

## Learning Path 1: Container Hosting

### Overview

This module covers monitoring and observability for Azure Kubernetes Service. You will learn how to enable Container Insights for log and metric collection, configure diagnostic settings for control plane logs, write KQL queries for troubleshooting, set up Prometheus metrics with Grafana dashboards, and configure alerts for common AKS issues.

### Learning Objectives

After completing this module, you should be able to:

- Enable and configure Container Insights for an AKS cluster
- Query container logs and metrics using KQL in Log Analytics
- Configure diagnostic settings for AKS control plane logs
- Enable managed Prometheus metrics collection
- Write KQL queries for common troubleshooting scenarios
- Configure alerts for pod failures, OOMKills, and resource exhaustion
- Use Live Logs and Live Console for real-time debugging
- Choose the right monitoring tool for a given scenario

### Exam Relevance

This topic falls under **Learning Path 1: Container Hosting**. Expect questions covering:

- Container Insights vs Prometheus (data store, query language, visualization)
- Control plane log categories and when to enable each
- KQL queries for pod status, events, and performance
- Alert configuration for AKS health scenarios
- Monitoring architecture (DaemonSet agent, Log Analytics, Azure Monitor workspace)

### Study Materials

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes on AKS monitoring |
| [cheat-sheet.md](cheat-sheet.md) | CLI commands, KQL queries, and exam tips |
| [practice-questions.md](practice-questions.md) | 10 exam-style practice questions with explanations |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step labs for Container Insights, diagnostics, and KQL |
| [code-examples/aks-monitoring.cs](code-examples/aks-monitoring.cs) | C# SDK examples for querying logs and enabling monitoring |
