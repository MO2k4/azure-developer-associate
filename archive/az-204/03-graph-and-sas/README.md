# Authentication, Graph, and SAS (Archived from AZ-204)

> **Archive notice:** Microsoft Identity Platform, MSAL, Microsoft Graph, and Shared Access Signatures are not part of the AI-200 exam scope. Managed identity content is covered in the AI-200 study guide under [Secrets and Configuration](../../06-secrets-and-configuration/). This content is preserved for AZ-204 reference.

## Original AZ-204 Domain

Domain 3: Implement Azure Security (15-20%)

---

## Learning Objectives

After completing this module, you should be able to:

- Explain the components of the Microsoft identity platform (app registrations, service principals, tokens)
- Implement authentication using MSAL for various application types
- Choose the correct OAuth 2.0 flow for a given scenario
- Configure permissions and consent for Microsoft Entra ID-protected APIs
- Generate and use shared access signatures (SAS) for Azure Storage
- Interact with Microsoft Graph API using REST and the .NET SDK
- Understand conditional access implications for developers

---

## Exam Relevance

This topic maps to the AZ-204 exam skill area:

> **Implement user authentication and authorization**
> - Authenticate and authorize users by using the Microsoft Identity platform
> - Authenticate and authorize users and apps by using Microsoft Entra ID
> - Create and implement shared access signatures
> - Implement solutions that interact with Microsoft Graph

Expect 3-5 questions on this topic. Common question patterns include:
- Choosing the right OAuth 2.0 flow for a scenario
- Selecting between delegated and application permissions
- Identifying the most secure SAS type (user delegation SAS)
- Configuring MSAL for token acquisition
- Building Microsoft Graph queries with OData parameters

---

## Microsoft Learn Modules

Study these official Microsoft Learn modules in order:

### 1. Explore the Microsoft Identity Platform
- [Microsoft identity platform overview](https://learn.microsoft.com/en-us/entra/identity-platform/v2-overview)
- [Application and service principal objects](https://learn.microsoft.com/en-us/entra/identity-platform/app-objects-and-service-principals)
- [Permissions and consent](https://learn.microsoft.com/en-us/entra/identity-platform/permissions-consent-overview)

### 2. Implement Authentication by Using the Microsoft Authentication Library
- [MSAL overview](https://learn.microsoft.com/en-us/entra/identity-platform/msal-overview)
- [Acquire and cache tokens using MSAL](https://learn.microsoft.com/en-us/entra/identity-platform/msal-acquire-cache-tokens)
- [Confidential client applications](https://learn.microsoft.com/en-us/entra/identity-platform/msal-client-applications)

### 3. Implement Shared Access Signatures
- [Grant limited access with SAS](https://learn.microsoft.com/en-us/azure/storage/common/storage-sas-overview)
- [Create a user delegation SAS](https://learn.microsoft.com/en-us/azure/storage/blobs/storage-blob-user-delegation-sas-create-dotnet)
- [Define a stored access policy](https://learn.microsoft.com/en-us/azure/storage/common/storage-stored-access-policy-define-dotnet)

### 4. Explore Microsoft Graph
- [Microsoft Graph overview](https://learn.microsoft.com/en-us/graph/overview)
- [Use the Microsoft Graph API](https://learn.microsoft.com/en-us/graph/use-the-api)
- [Microsoft Graph SDKs overview](https://learn.microsoft.com/en-us/graph/sdks/sdks-overview)

---

## Study Materials in This Module

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes |
| [code-examples/msal-auth.cs](code-examples/msal-auth.cs) | MSAL authentication code examples |
| [code-examples/microsoft-graph.cs](code-examples/microsoft-graph.cs) | Microsoft Graph SDK examples |
| [code-examples/sas-tokens.cs](code-examples/sas-tokens.cs) | SAS token generation examples |
| [practice-questions.md](practice-questions.md) | 15 exam-style practice questions |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step lab exercises |
| [cheat-sheet.md](cheat-sheet.md) | Quick reference for exam day |

---

## Prerequisites

- Azure subscription (free tier works for all labs)
- .NET 8 SDK
- Visual Studio 2022 or VS Code with C# extension
- Azure CLI installed and configured
- Microsoft Graph Explorer access (https://developer.microsoft.com/en-us/graph/graph-explorer)
