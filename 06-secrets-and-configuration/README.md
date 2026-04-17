# Learning Path 6: Secrets and Configuration

Manage secrets, configuration, and feature flags for AI applications using Key Vault and App Configuration.

## Topics

| # | Topic | Status | Description |
|---|-------|--------|-------------|
| 01 | [Key Vault](01-key-vault/) | Migrated | Secrets, keys, certificates, managed identities |
| 02 | [App Configuration](02-app-configuration/) | Migrated | Key-value config, feature flags, sentinel keys |

## AI-200 Exam Relevance

Secret management and configuration are foundational for AI applications. Every Azure OpenAI deployment needs API keys stored in Key Vault. Feature flags enable gradual AI model rollouts. Managed identities provide credential-free access to all Azure AI services.

## What Changed from AZ-204

- Key Vault and App Configuration content carries over largely unchanged
- Managed identities remain critical and are expanded for AKS workload identity scenarios
- SAS tokens and Microsoft Graph are no longer tested (archived)
