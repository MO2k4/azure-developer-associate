# App Service Container Deployment

## Learning Path 1: Container Hosting

### Overview

Azure App Service supports deploying custom container images alongside traditional code deployments. This module focuses specifically on container deployment to App Service -- the simplest path for running containerized AI applications in Azure.

### AI-200 Relevance

App Service container deployment is the easiest way to host a containerized AI model endpoint. It provides managed TLS, custom domains, deployment slots, and autoscaling without Kubernetes complexity.

### Learning Objectives

1. Deploy custom containers to App Service (Linux)
2. Configure multi-container deployments with Docker Compose
3. Set up continuous deployment from ACR
4. Configure deployment slots for blue/green deployments
5. Manage application settings and connection strings

### Study Materials

| File | Description |
|------|-------------|
| [notes.md](notes.md) | App Service notes (full AZ-204 scope -- to be narrowed to containers in Chunk 2) |
| [code-examples/](code-examples/) | Configuration and deployment examples |
| [practice-questions.md](practice-questions.md) | Practice questions |
| [hands-on-lab.md](hands-on-lab.md) | Lab exercises |
| [cheat-sheet.md](cheat-sheet.md) | Quick reference |

### Microsoft Learn

- [Deploy a containerized app to Azure App Services](https://learn.microsoft.com/en-us/training/modules/deploy-run-container-app-service/)
