# Implement Secure Azure Solutions

## Domain 3: Implement Azure Security (15-20%)

### Overview

This module covers implementing secure Azure solutions, focusing on three core services that form the backbone of Azure application security: **Azure Key Vault**, **Managed Identities**, and **Azure App Configuration**. These services work together to ensure secrets are properly managed, authentication is handled without credentials in code, and configuration is centralized and secure.

### Exam Weight and Relevance

This topic falls under **Domain 3: Implement Azure Security**, which accounts for **15-20%** of the AZ-204 exam. Questions typically focus on:

- Choosing the correct Key Vault object type (key vs secret vs certificate)
- Understanding vault access policy vs Azure RBAC authorization
- Knowing when to use system-assigned vs user-assigned managed identities
- Configuring App Configuration with feature flags and Key Vault references
- Using `DefaultAzureCredential` to authenticate to Azure services
- Understanding soft delete and purge protection behavior

### Learning Objectives

After completing this module, you should be able to:

1. Create and configure Azure Key Vault instances
2. Store and retrieve secrets, keys, and certificates using the .NET SDK
3. Configure vault access policies and Azure RBAC for Key Vault
4. Implement system-assigned and user-assigned managed identities
5. Use `DefaultAzureCredential` to authenticate to Azure services
6. Configure Azure App Configuration with key-value pairs and feature flags
7. Implement dynamic configuration refresh using sentinel keys
8. Integrate Key Vault references in App Configuration and App Service
9. Apply the principle of least privilege across all security implementations

### Study Materials in This Module

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes |
| [code-examples/keyvault-operations.cs](code-examples/keyvault-operations.cs) | Key Vault SDK operations in C# |
| [code-examples/managed-identity.cs](code-examples/managed-identity.cs) | Managed identity usage patterns |
| [code-examples/app-configuration.cs](code-examples/app-configuration.cs) | App Configuration with feature flags |
| [practice-questions.md](practice-questions.md) | 15 exam-style practice questions |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step lab exercises |
| [cheat-sheet.md](cheat-sheet.md) | Quick reference for exam day |

### Microsoft Learn Modules

- [Implement Azure Key Vault](https://learn.microsoft.com/en-us/training/modules/implement-azure-key-vault/)
- [Implement managed identities](https://learn.microsoft.com/en-us/training/modules/implement-managed-identities/)
- [Implement Azure App Configuration](https://learn.microsoft.com/en-us/training/modules/implement-azure-app-configuration/)

### Microsoft Documentation

- [Azure Key Vault documentation](https://learn.microsoft.com/en-us/azure/key-vault/)
- [Managed identities for Azure resources](https://learn.microsoft.com/en-us/azure/active-directory/managed-identities-azure-resources/overview)
- [Azure App Configuration documentation](https://learn.microsoft.com/en-us/azure/azure-app-configuration/)
- [Azure Identity client library for .NET](https://learn.microsoft.com/en-us/dotnet/api/overview/azure/identity-readme)

### Prerequisites

- Basic understanding of Azure services (App Service, Azure Functions)
- Familiarity with C# and .NET
- Azure subscription (free tier is sufficient for labs)
- Azure CLI installed locally or access to Azure Cloud Shell
