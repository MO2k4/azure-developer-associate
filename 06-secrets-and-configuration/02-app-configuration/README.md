# Azure App Configuration

## Learning Path 6: Secrets and Configuration

### Overview

Azure App Configuration is a managed service for centralizing application settings and feature flags. It complements Key Vault (for secrets) by providing dynamic configuration management, label-based environments, and feature flag capabilities.

### AI-200 Relevance

App Configuration is used to manage:
- Feature flags for AI feature rollouts (e.g., enabling a new model version for a percentage of users)
- Centralized settings for AI endpoints, model versions, and prompt templates
- Environment-specific configurations across dev/staging/production
- Key Vault references for secrets alongside non-secret configuration

### Learning Objectives

After completing this module, you should be able to:

1. Create and configure Azure App Configuration stores
2. Manage key-value pairs with labels for environment separation
3. Implement feature flags with targeting and time-window filters
4. Configure dynamic refresh using sentinel keys
5. Integrate Key Vault references in App Configuration

### Study Materials

| File | Description |
|------|-------------|
| [notes.md](notes.md) | App Configuration concepts, feature flags, and refresh patterns |
| [code-examples/app-configuration.cs](code-examples/app-configuration.cs) | App Configuration SDK patterns |
| [practice-questions.md](practice-questions.md) | Practice questions |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step lab exercises |
| [cheat-sheet.md](cheat-sheet.md) | Quick reference |

### Microsoft Learn

- [Implement Azure App Configuration](https://learn.microsoft.com/en-us/training/modules/implement-azure-app-configuration/)
