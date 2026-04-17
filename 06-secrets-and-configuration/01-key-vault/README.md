# Azure Key Vault and Managed Identities

## Learning Path 6: Secrets and Configuration

### Overview

This module covers Azure Key Vault for secret, key, and certificate management, and Managed Identities for credential-free authentication to Azure services. These are foundational skills for the AI-200 exam -- every AI application needs secure access to model endpoints, connection strings, and API keys.

### AI-200 Relevance

Key Vault and managed identities appear across multiple AI-200 learning paths:
- Storing Azure OpenAI API keys and connection strings
- Authenticating to Cosmos DB, Redis, and PostgreSQL from application code
- Key Vault references in App Service and Container Apps
- Workload identity for AKS pods accessing Azure services

### Learning Objectives

After completing this module, you should be able to:

1. Create and configure Azure Key Vault instances with RBAC authorization
2. Store and retrieve secrets, keys, and certificates using the .NET SDK
3. Implement system-assigned and user-assigned managed identities
4. Use `DefaultAzureCredential` for environment-agnostic authentication
5. Configure Key Vault references in App Service settings
6. Apply least-privilege access patterns for Key Vault

### Study Materials

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Key Vault, managed identities, and authentication patterns |
| [code-examples/keyvault-operations.cs](code-examples/keyvault-operations.cs) | Key Vault SDK operations in C# |
| [code-examples/managed-identity.cs](code-examples/managed-identity.cs) | Managed identity usage patterns |
| [practice-questions.md](practice-questions.md) | Practice questions |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step lab exercises |
| [cheat-sheet.md](cheat-sheet.md) | Quick reference |

### Microsoft Learn

- [Implement Azure Key Vault](https://learn.microsoft.com/en-us/training/modules/implement-azure-key-vault/)
- [Implement managed identities](https://learn.microsoft.com/en-us/training/modules/implement-managed-identities/)
