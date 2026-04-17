# PostgreSQL Fundamentals

## Learning Path 3: PostgreSQL Vector Search

### Overview

This module covers Azure Database for PostgreSQL Flexible Server — the managed PostgreSQL service used as the foundation for vector search workloads in AI-200. You must understand how to provision a Flexible Server, authenticate with Microsoft Entra ID, configure TLS connections, enable connection pooling with PgBouncer, perform basic SQL operations, and connect from Python using psycopg.

### Learning Objectives

After completing this module, you should be able to:

- Provision an Azure Database for PostgreSQL Flexible Server
- Configure Microsoft Entra ID authentication for PostgreSQL
- Establish TLS-encrypted connections to Flexible Server
- Enable and configure built-in PgBouncer connection pooling
- Perform CRUD operations using SQL and psycopg
- Manage server parameters and networking rules

### Exam Relevance

This topic falls under **"Implement vector search solutions"** within the AI-200 data tier. Expect 2-3 questions covering:

- Flexible Server vs Single Server (Single Server is retired)
- Entra ID authentication configuration
- PgBouncer pooling modes and when to use each
- Connection string formats and TLS requirements
- Python psycopg integration patterns

### Microsoft Learn Resources

| Resource | Link |
|----------|------|
| Azure Database for PostgreSQL Flexible Server overview | https://learn.microsoft.com/en-us/azure/postgresql/flexible-server/overview |
| Configure Microsoft Entra authentication | https://learn.microsoft.com/en-us/azure/postgresql/flexible-server/how-to-configure-sign-in-azure-ad-authentication |
| PgBouncer in Flexible Server | https://learn.microsoft.com/en-us/azure/postgresql/flexible-server/concepts-pgbouncer |
| Connect with Python | https://learn.microsoft.com/en-us/azure/postgresql/flexible-server/connect-python |

### Study Materials in This Module

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes for Flexible Server fundamentals |
| [cheat-sheet.md](cheat-sheet.md) | CLI commands, defaults, connection strings, gotchas |
| [practice-questions.md](practice-questions.md) | 10 exam-style practice questions with explanations |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step labs: provision, connect, query |
| [code-examples/](code-examples/) | Python psycopg examples |
