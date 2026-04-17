# Learning Path 1: Container Hosting

Build, deploy, and operate containerized AI applications on Azure using ACR, App Service, Container Apps, and AKS.

## Topics

| # | Topic | Status | Description |
|---|-------|--------|-------------|
| 01 | [Container Registry](01-container-registry/) | Migrated | ACR tiers, ACR Tasks, image management |
| 02 | [App Service Containers](02-app-service-containers/) | Migrated | Container deployment to App Service |
| 03 | [Container Apps](03-container-apps/) | Migrated | Serverless containers, KEDA scaling, Dapr |
| 04 | [AKS Deployment](04-aks-deployment/) | Placeholder | Cluster creation, workload deployment |
| 05 | [AKS Configuration](05-aks-configuration/) | Placeholder | Networking, identity, storage |
| 06 | [AKS Monitoring](06-aks-monitoring/) | Placeholder | Container Insights, Prometheus, Grafana |

## AI-200 Exam Relevance

Container hosting is central to the AI-200 exam. AKS is new relative to AZ-204, reflecting the shift toward production-grade container orchestration for AI workloads. Container Apps remains important for event-driven and serverless AI scenarios.

## Study Order

1. Start with Container Registry (foundation for all container work)
2. Choose your deployment target: App Service Containers (simplest), Container Apps (serverless), or AKS (full control)
3. For AKS, work through deployment, configuration, and monitoring in order
