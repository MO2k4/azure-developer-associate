# Develop Solutions that Use Azure Blob Storage

## AZ-204 Exam Domain 2: Develop for Azure Storage (15-20%)

### Overview

Azure Blob Storage is Microsoft's object storage solution for the cloud, optimized for storing massive amounts of unstructured data. This is one of the most heavily tested topics on the AZ-204 exam, covering SDK operations, access tiers, lifecycle management, security (SAS tokens, RBAC), and concurrency control.

### Learning Objectives

After completing this module, you should be able to:

- Describe the Azure Blob Storage resource hierarchy (account > container > blob)
- Choose the correct storage account type and access tier for a given scenario
- Interact with Blob Storage using the Azure SDK for .NET (BlobServiceClient, BlobContainerClient, BlobClient)
- Set and retrieve blob properties and metadata via the SDK and REST API
- Implement lifecycle management policies to automate tier transitions and deletion
- Create and use Shared Access Signatures (SAS) — account, service, and user delegation
- Implement stored access policies for granular SAS management
- Use leases for pessimistic concurrency control
- Configure immutable storage with time-based retention and legal holds
- Host static websites on Blob Storage

### Exam Skills Measured

- **Create and configure a blob storage account** (redundancy, access tiers, lifecycle policies)
- **Interact with data using the SDK** (upload, download, list, copy, delete, metadata)
- **Implement blob security** (SAS tokens, stored access policies, Microsoft Entra ID + RBAC)
- **Implement blob lifecycle management** (rules, filters, actions, tier transitions)

### Study Materials in This Module

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes covering all exam topics |
| [code-examples/blob-operations.cs](code-examples/blob-operations.cs) | C# SDK examples for CRUD operations, metadata, listing, copying |
| [code-examples/blob-lifecycle.cs](code-examples/blob-lifecycle.cs) | C# examples for lifecycle policies, tiers, leases, SAS tokens |
| [practice-questions.md](practice-questions.md) | 15 exam-style questions with detailed answers |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step lab exercises with CLI and C# code |
| [cheat-sheet.md](cheat-sheet.md) | Quick-reference tables, CLI commands, exam gotchas |

### Microsoft Learn Resources

- [Explore Azure Blob Storage](https://learn.microsoft.com/en-us/training/modules/explore-azure-blob-storage/)
- [Manage the Azure Blob Storage lifecycle](https://learn.microsoft.com/en-us/training/modules/manage-azure-blob-storage-lifecycle/)
- [Work with Azure Blob Storage](https://learn.microsoft.com/en-us/training/modules/work-azure-blob-storage/)
- [Azure Storage documentation](https://learn.microsoft.com/en-us/azure/storage/blobs/)
- [Azure.Storage.Blobs SDK reference](https://learn.microsoft.com/en-us/dotnet/api/azure.storage.blobs)

### Key NuGet Packages

```
Azure.Storage.Blobs        // Core blob operations
Azure.Storage.Blobs.Models  // Model types (BlobProperties, etc.)
Azure.Identity              // DefaultAzureCredential for Entra ID auth
```

### Prerequisites

- Azure subscription (free tier works)
- .NET 6+ SDK installed
- Azure CLI installed
- Visual Studio Code or Visual Studio
