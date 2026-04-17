# AI-200 Migration — Chunk 3: Vector Databases (SPLIT)

This monolithic plan has been split into focused, per-topic plans to make implementation and review easier. See the new plan files below — each contains the full 5-file treatment and checklists extracted from the original plan.

New per-topic plans (created):

- docs/superpowers/plans/2026-04-17-ai200-chunk3-postgresql-fundamentals.md
- docs/superpowers/plans/2026-04-17-ai200-chunk3-pgvector-embeddings.md
- docs/superpowers/plans/2026-04-17-ai200-chunk3-vector-search-optimization.md
- docs/superpowers/plans/2026-04-17-ai200-chunk3-redis-data-operations.md
- docs/superpowers/plans/2026-04-17-ai200-chunk3-redis-event-messaging.md
- docs/superpowers/plans/2026-04-17-ai200-chunk3-redis-vector-storage.md

Notes

- The original monolithic content remains in this file below this notice for reference and archival. Implementers should use the new per-topic files as the authoritative task lists.
- Suggested commit strategy: one commit per topic when creating the 5-file treatment and code examples.

---

## Task Block 1: PostgreSQL Fundamentals

### Step 1.1 — Write `03-postgresql-vector-search/01-postgresql-fundamentals/README.md`

- [ ] Replace the placeholder README at `03-postgresql-vector-search/01-postgresql-fundamentals/README.md`

```markdown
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
```

### Step 1.2 — Write `03-postgresql-vector-search/01-postgresql-fundamentals/notes.md`

- [ ] Create `03-postgresql-vector-search/01-postgresql-fundamentals/notes.md`

```markdown
# PostgreSQL Fundamentals - Study Notes

## 1. Azure Database for PostgreSQL Flexible Server

### What is Flexible Server?

Azure Database for PostgreSQL Flexible Server is a fully managed relational database service running PostgreSQL community edition. It replaces the retired Single Server and Hyperscale (Citus) deployment options as the sole managed PostgreSQL offering in Azure.

### Single Server vs Flexible Server

| Feature | Single Server (Retired) | Flexible Server |
|---------|------------------------|-----------------|
| **Status** | Retired Sept 2025 | Active, recommended |
| **PostgreSQL versions** | 9.5–11 | 13–16 |
| **High availability** | Single zone | Same-zone and zone-redundant |
| **Maintenance window** | Azure-controlled | Custom schedule supported |
| **PgBouncer** | Not built-in | Built-in |
| **Stop/Start** | No | Yes (cost savings) |
| **Compute tiers** | Basic, GP, Memory Optimized | Burstable, GP, Memory Optimized |
| **Extensions** | Limited | 60+ including pgvector |

**Exam tip:** Single Server is retired. If a question mentions migrating from Single Server, the answer is always Flexible Server. There is no other managed PostgreSQL option in Azure.

### Compute Tiers

| Tier | vCPUs | Use Case |
|------|-------|----------|
| **Burstable** (B-series) | 1–20 | Dev/test, low-traffic workloads |
| **General Purpose** (D-series) | 2–96 | Production, balanced compute/memory |
| **Memory Optimized** (E-series) | 2–96 | Real-time analytics, large caches, vector workloads |

**Exam tip:** Memory Optimized is the recommended tier for pgvector workloads because vector operations are memory-intensive. Burstable is the cheapest tier but has variable CPU performance.

### Storage

- Storage ranges from 32 GiB to 32 TiB
- Storage auto-grow is supported and enabled by default
- Storage can only be increased, never decreased
- Premium SSD and Premium SSD v2 available
- IOPS scale with storage size (or can be provisioned independently with SSD v2)

### High Availability

| Mode | Description | RPO | RTO |
|------|-------------|-----|-----|
| **Same-zone HA** | Primary and standby in the same availability zone | 0 (synchronous) | 60–120s |
| **Zone-redundant HA** | Primary and standby in different availability zones | 0 (synchronous) | 60–120s |

**Exam tip:** Both HA modes use synchronous replication with zero data loss. Zone-redundant HA protects against zone failures but has slightly higher network latency between primary and standby.

### Stop/Start Capability

- Flexible Server supports Stop/Start to save costs during non-production hours
- When stopped, you pay only for storage (no compute charges)
- Automatically restarts after 7 days if not manually started
- Cannot stop a server with HA enabled — must disable HA first

---

## 2. Microsoft Entra ID Authentication

### How It Works

Flexible Server supports three authentication modes:

| Mode | Description |
|------|-------------|
| **PostgreSQL authentication only** | Traditional username/password |
| **Microsoft Entra authentication only** | Entra ID tokens only; password auth disabled |
| **PostgreSQL and Microsoft Entra authentication** | Both methods accepted |

### Configuring Entra ID Authentication

1. Enable Entra ID authentication on the server
2. Set an Entra ID administrator (user, group, or service principal)
3. Create database roles mapped to Entra ID identities
4. Connect using access tokens instead of passwords

```bash
# Set an Entra ID administrator
az postgres flexible-server ad-admin create \
  --resource-group myRG \
  --server-name myserver \
  --display-name "DB Admins" \
  --object-id <entra-group-object-id> \
  --type Group
```

### Connecting with Entra ID Token (Python)

```python
from azure.identity import DefaultAzureCredential

# Get an access token for PostgreSQL
credential = DefaultAzureCredential()
token = credential.get_token("https://ossrdbms-aad.database.windows.net/.default")

# Use the token as the password
conn = psycopg.connect(
    host="myserver.postgres.database.azure.com",
    dbname="mydb",
    user="user@domain.com",
    password=token.token,
    sslmode="require"
)
```

**Exam tip:** The resource scope for PostgreSQL Entra tokens is `https://ossrdbms-aad.database.windows.net/.default`. This is different from the Azure SQL Database scope. Tokens expire after ~1 hour and must be refreshed.

---

## 3. TLS Connections

### TLS Requirements

- TLS 1.2 is enforced by default on Flexible Server
- TLS 1.0 and 1.1 are not supported
- The `require_secure_transport` server parameter is ON by default
- Connections without TLS are rejected

### SSL Modes

| Mode | Encryption | Certificate Validation | Use Case |
|------|-----------|----------------------|----------|
| `disable` | No | No | Blocked by default |
| `allow` | Optional | No | Not recommended |
| `prefer` | If available | No | Default for some clients |
| `require` | Yes | No | Minimum for production |
| `verify-ca` | Yes | CA certificate verified | Recommended |
| `verify-full` | Yes | CA + hostname verified | Most secure |

**Exam tip:** For Azure production workloads, use `sslmode=verify-full` with the DigiCert Global Root G2 certificate. The `require` mode encrypts but does not verify the server identity, leaving connections vulnerable to MITM attacks.

### Downloading the CA Certificate

```bash
# Download the DigiCert Global Root G2 certificate
curl -o DigiCertGlobalRootG2.crt.pem \
  https://dl.cacerts.digicert.com/DigiCertGlobalRootG2.crt.pem
```

---

## 4. Connection Pooling with PgBouncer

### Why Connection Pooling?

PostgreSQL creates a new OS process for each connection. Each process consumes ~5-10 MB of memory. Without pooling, a spike in application connections can exhaust server memory and CPU.

### Built-in PgBouncer

Flexible Server includes PgBouncer as a built-in connection pooler — no separate deployment needed.

```bash
# Enable PgBouncer
az postgres flexible-server parameter set \
  --resource-group myRG \
  --server-name myserver \
  --name pgbouncer.enabled \
  --value true
```

### PgBouncer Pooling Modes

| Mode | Behavior | Use Case |
|------|----------|----------|
| **Transaction** (default) | Server connection returned to pool after each transaction | Most applications; best pool utilization |
| **Session** | Server connection held until client disconnects | Apps using session-level features (prepared statements, temp tables) |
| **Statement** | Server connection returned after each statement | Simple queries only; multi-statement transactions fail |

**Exam tip:** Transaction mode is the default and recommended mode. Session mode defeats the purpose of pooling because each client monopolizes a server connection. Statement mode breaks multi-statement transactions.

### PgBouncer Connection Details

| Parameter | Value |
|-----------|-------|
| **Port** | 6432 (PgBouncer) vs 5432 (direct PostgreSQL) |
| **Default pool size** | 50 per database/user pair |
| **Max client connections** | 2500 |

**Exam tip:** When PgBouncer is enabled, connect on port 6432, not 5432. If a question shows a connection string with port 5432 and asks about pooling, PgBouncer is being bypassed.

### Key PgBouncer Parameters

| Parameter | Default | Description |
|-----------|---------|-------------|
| `pgbouncer.default_pool_size` | 50 | Server connections per user/database pair |
| `pgbouncer.max_client_conn` | 2500 | Maximum client connections |
| `pgbouncer.pool_mode` | transaction | Pooling mode |
| `pgbouncer.min_pool_size` | 0 | Minimum server connections to keep open |
| `pgbouncer.stats_users` | (none) | Users who can query PgBouncer stats |

---

## 5. Basic SQL Operations

### Creating Tables

```sql
-- Create a table for storing documents
CREATE TABLE documents (
    id SERIAL PRIMARY KEY,
    title VARCHAR(255) NOT NULL,
    content TEXT,
    created_at TIMESTAMPTZ DEFAULT NOW(),
    updated_at TIMESTAMPTZ DEFAULT NOW(),
    metadata JSONB DEFAULT '{}'::jsonb
);

-- Create an index on the JSONB column
CREATE INDEX idx_documents_metadata ON documents USING GIN (metadata);
```

### CRUD Operations

```sql
-- INSERT
INSERT INTO documents (title, content, metadata)
VALUES ('AI Overview', 'Introduction to artificial intelligence...', '{"category": "ai", "tags": ["intro"]}')
RETURNING id, created_at;

-- SELECT with JSONB filtering
SELECT id, title, created_at
FROM documents
WHERE metadata @> '{"category": "ai"}'
ORDER BY created_at DESC
LIMIT 10;

-- UPDATE
UPDATE documents
SET content = 'Updated content...', updated_at = NOW()
WHERE id = 1
RETURNING id, updated_at;

-- DELETE
DELETE FROM documents WHERE id = 1;

-- UPSERT (INSERT ... ON CONFLICT)
INSERT INTO documents (id, title, content)
VALUES (1, 'AI Overview', 'New content...')
ON CONFLICT (id) DO UPDATE
SET content = EXCLUDED.content, updated_at = NOW();
```

### JSONB Operations

```sql
-- Access a nested JSONB field
SELECT metadata->>'category' AS category FROM documents;

-- Check if a key exists
SELECT * FROM documents WHERE metadata ? 'tags';

-- Add/update a JSONB key
UPDATE documents
SET metadata = metadata || '{"reviewed": true}'::jsonb
WHERE id = 1;

-- Remove a JSONB key
UPDATE documents
SET metadata = metadata - 'reviewed'
WHERE id = 1;
```

**Exam tip:** JSONB is heavily used in AI workloads for storing metadata alongside embeddings. The `@>` containment operator and `GIN` indexes are the key JSONB query patterns.

---

## 6. Python psycopg Integration

### psycopg vs psycopg2

| Library | Description | Use Case |
|---------|-------------|----------|
| **psycopg** (v3) | Modern, async-capable, type-safe | New projects (recommended) |
| **psycopg2** | Legacy, widely used, C-based | Existing projects, maximum compatibility |

**Exam tip:** AI-200 uses psycopg (v3). It supports async operations, pipeline mode, and better type handling for extensions like pgvector.

### Connection Patterns

```python
import psycopg

# Simple connection (context manager auto-closes)
with psycopg.connect(
    host="myserver.postgres.database.azure.com",
    dbname="mydb",
    user="adminuser",
    password="secret",
    sslmode="require"
) as conn:
    with conn.cursor() as cur:
        cur.execute("SELECT version()")
        print(cur.fetchone())

# Connection string format
conninfo = (
    "host=myserver.postgres.database.azure.com "
    "dbname=mydb user=adminuser password=secret sslmode=require"
)
with psycopg.connect(conninfo) as conn:
    pass

# Async connection
import asyncio

async def query_async():
    async with await psycopg.AsyncConnection.connect(conninfo) as conn:
        async with conn.cursor() as cur:
            await cur.execute("SELECT 1")
            result = await cur.fetchone()
            print(result)

asyncio.run(query_async())
```

### Connection Pooling in psycopg

```python
from psycopg_pool import ConnectionPool

# Create a connection pool
pool = ConnectionPool(
    conninfo="host=myserver.postgres.database.azure.com dbname=mydb ...",
    min_size=5,
    max_size=20,
    max_idle=300  # seconds before idle connections are closed
)

# Use a connection from the pool
with pool.connection() as conn:
    with conn.cursor() as cur:
        cur.execute("SELECT * FROM documents LIMIT 10")
        rows = cur.fetchall()
        for row in rows:
            print(row)

# Close the pool when the application shuts down
pool.close()
```

**Exam tip:** Use psycopg_pool for application-level pooling in combination with PgBouncer for server-level pooling. Application-level pooling reduces the overhead of creating psycopg connection objects. PgBouncer reduces the number of PostgreSQL backend processes.

### Parameterized Queries (Preventing SQL Injection)

```python
# CORRECT: parameterized query
cur.execute(
    "SELECT * FROM documents WHERE title = %s AND metadata @> %s",
    ("AI Overview", '{"category": "ai"}')
)

# WRONG: string formatting (SQL injection risk)
# cur.execute(f"SELECT * FROM documents WHERE title = '{title}'")
```

### Batch Operations

```python
# executemany for bulk inserts
data = [
    ("Doc 1", "Content 1"),
    ("Doc 2", "Content 2"),
    ("Doc 3", "Content 3"),
]
cur.executemany(
    "INSERT INTO documents (title, content) VALUES (%s, %s)",
    data
)

# COPY for high-performance bulk loading
with cur.copy("COPY documents (title, content) FROM STDIN") as copy:
    for title, content in data:
        copy.write_row((title, content))
```
```

### Step 1.3 — Write `03-postgresql-vector-search/01-postgresql-fundamentals/cheat-sheet.md`

- [ ] Create `03-postgresql-vector-search/01-postgresql-fundamentals/cheat-sheet.md`

```markdown
# Cheat Sheet - PostgreSQL Fundamentals

## Azure CLI — Flexible Server Management

```bash
# Create a Flexible Server
az postgres flexible-server create \
  --resource-group myRG \
  --name myserver \
  --location eastus \
  --tier GeneralPurpose \
  --sku-name Standard_D4ds_v5 \
  --storage-size 128 \
  --version 16 \
  --admin-user adminuser \
  --admin-password 'P@ssw0rd1234!' \
  --public-access 0.0.0.0

# List all Flexible Servers in a resource group
az postgres flexible-server list \
  --resource-group myRG --output table

# Show server details
az postgres flexible-server show \
  --resource-group myRG --name myserver

# Update compute tier and SKU
az postgres flexible-server update \
  --resource-group myRG --name myserver \
  --tier MemoryOptimized --sku-name Standard_E4ds_v5

# Stop the server (saves compute costs)
az postgres flexible-server stop \
  --resource-group myRG --name myserver

# Start the server
az postgres flexible-server start \
  --resource-group myRG --name myserver

# Restart the server
az postgres flexible-server restart \
  --resource-group myRG --name myserver

# Delete the server
az postgres flexible-server delete \
  --resource-group myRG --name myserver --yes
```

## Networking and Firewall

```bash
# Add a firewall rule (public access)
az postgres flexible-server firewall-rule create \
  --resource-group myRG --name myserver \
  --rule-name AllowMyIP \
  --start-ip-address 203.0.113.10 \
  --end-ip-address 203.0.113.10

# Allow all Azure services
az postgres flexible-server firewall-rule create \
  --resource-group myRG --name myserver \
  --rule-name AllowAzureServices \
  --start-ip-address 0.0.0.0 \
  --end-ip-address 0.0.0.0

# List firewall rules
az postgres flexible-server firewall-rule list \
  --resource-group myRG --name myserver --output table

# Delete a firewall rule
az postgres flexible-server firewall-rule delete \
  --resource-group myRG --name myserver \
  --rule-name AllowMyIP --yes
```

## Entra ID Authentication

```bash
# Set an Entra ID administrator
az postgres flexible-server ad-admin create \
  --resource-group myRG --server-name myserver \
  --display-name "DBA Team" \
  --object-id <entra-group-object-id> \
  --type Group

# List Entra ID administrators
az postgres flexible-server ad-admin list \
  --resource-group myRG --server-name myserver

# Remove Entra ID administrator
az postgres flexible-server ad-admin delete \
  --resource-group myRG --server-name myserver \
  --object-id <entra-group-object-id>

# Get an access token for PostgreSQL
az account get-access-token \
  --resource-type oss-rdbms \
  --query accessToken --output tsv
```

## Server Parameters (PgBouncer and TLS)

```bash
# Enable PgBouncer
az postgres flexible-server parameter set \
  --resource-group myRG --server-name myserver \
  --name pgbouncer.enabled --value true

# Set PgBouncer pool mode
az postgres flexible-server parameter set \
  --resource-group myRG --server-name myserver \
  --name pgbouncer.pool_mode --value transaction

# Set PgBouncer default pool size
az postgres flexible-server parameter set \
  --resource-group myRG --server-name myserver \
  --name pgbouncer.default_pool_size --value 100

# Show a server parameter
az postgres flexible-server parameter show \
  --resource-group myRG --server-name myserver \
  --name require_secure_transport

# List all server parameters
az postgres flexible-server parameter list \
  --resource-group myRG --server-name myserver --output table
```

## psql Connection Commands

```bash
# Connect via psql (direct, port 5432)
psql "host=myserver.postgres.database.azure.com \
  port=5432 dbname=mydb user=adminuser \
  password=P@ssw0rd1234! sslmode=require"

# Connect via PgBouncer (port 6432)
psql "host=myserver.postgres.database.azure.com \
  port=6432 dbname=mydb user=adminuser \
  password=P@ssw0rd1234! sslmode=require"

# Connect with Entra ID token
export PGPASSWORD=$(az account get-access-token \
  --resource-type oss-rdbms --query accessToken -o tsv)
psql "host=myserver.postgres.database.azure.com \
  port=5432 dbname=mydb user=user@domain.com sslmode=require"
```

## Python Connection Snippets

```python
# pip install psycopg[binary] psycopg_pool azure-identity

# Basic connection
import psycopg
conn = psycopg.connect(
    "host=myserver.postgres.database.azure.com dbname=mydb "
    "user=adminuser password=secret sslmode=require"
)

# Connection with Entra ID token
from azure.identity import DefaultAzureCredential
cred = DefaultAzureCredential()
token = cred.get_token("https://ossrdbms-aad.database.windows.net/.default")
conn = psycopg.connect(
    host="myserver.postgres.database.azure.com",
    dbname="mydb", user="user@domain.com",
    password=token.token, sslmode="require"
)

# Connection pool
from psycopg_pool import ConnectionPool
pool = ConnectionPool(conninfo="...", min_size=5, max_size=20)
with pool.connection() as conn:
    conn.execute("SELECT 1")
```

---

## Important Defaults

### Flexible Server Defaults

| Setting | Default |
|---------|---------|
| PostgreSQL version | 16 (latest) |
| Compute tier | Burstable |
| Compute SKU | Standard_B1ms |
| Storage | 32 GiB |
| Storage auto-grow | Enabled |
| Backup retention | 7 days |
| Geo-redundant backup | Disabled |
| High availability | Disabled |
| TLS version | 1.2 (minimum) |
| require_secure_transport | ON |
| Public access | Enabled (no firewall rules) |
| PgBouncer | Disabled |

### PgBouncer Defaults

| Setting | Default |
|---------|---------|
| Port | 6432 |
| Pool mode | Transaction |
| Default pool size | 50 |
| Max client connections | 2500 |
| Min pool size | 0 |
| Server idle timeout | 600 seconds |

### Connection String Formats

| Format | Example |
|--------|---------|
| **Direct (port 5432)** | `host=myserver.postgres.database.azure.com port=5432 dbname=mydb user=admin password=secret sslmode=require` |
| **PgBouncer (port 6432)** | `host=myserver.postgres.database.azure.com port=6432 dbname=mydb user=admin password=secret sslmode=require` |
| **ADO.NET style** | `Server=myserver.postgres.database.azure.com;Database=mydb;Port=5432;User Id=admin;Password=secret;Ssl Mode=Require;` |

---

## Common Exam Gotchas

### Flexible Server Gotchas

1. **Single Server is retired.** Any migration question → Flexible Server.
2. **Storage can only grow, never shrink.** Plan storage size carefully.
3. **Stopped servers restart automatically after 7 days.**
4. **HA must be disabled before stopping** the server.
5. **Burstable tier does not support HA.** GP and Memory Optimized only.
6. **Entra ID token scope** is `https://ossrdbms-aad.database.windows.net/.default` — different from Azure SQL.

### PgBouncer Gotchas

1. **Port 6432 for PgBouncer**, port 5432 for direct connections.
2. **Transaction mode breaks** prepared statements and temp tables across transactions.
3. **Session mode defeats pooling** — each client holds a server connection until disconnect.
4. **Statement mode breaks multi-statement transactions** — only single statements allowed.
5. **PgBouncer is disabled by default** — must explicitly enable it.

### Connection Gotchas

1. **TLS 1.2 is mandatory** — older TLS versions are rejected.
2. **`sslmode=require`** encrypts but does NOT verify server identity.
3. **`sslmode=verify-full`** is recommended for production — verifies CA and hostname.
4. **Entra tokens expire in ~1 hour** — applications must handle token refresh.
5. **Firewall rules with `0.0.0.0`** allow all Azure services, not all internet traffic.
```

### Step 1.4 — Write `03-postgresql-vector-search/01-postgresql-fundamentals/practice-questions.md`

- [ ] Create `03-postgresql-vector-search/01-postgresql-fundamentals/practice-questions.md`

```markdown
# Practice Questions - PostgreSQL Fundamentals

## Question 1 - Flexible Server Compute Tiers

Your team is deploying a PostgreSQL database that will store vector embeddings and run similarity searches. The workload requires consistent high memory for vector operations. Which compute tier should you select?

- A) Burstable
- B) General Purpose
- C) Memory Optimized
- D) Basic

<details>
<summary>Answer</summary>

**C) Memory Optimized**

Memory Optimized (E-series) provides the highest memory-to-vCPU ratio, making it ideal for vector workloads that require large amounts of memory for index operations and similarity searches. Burstable has variable CPU performance and is suited for dev/test. General Purpose works for balanced workloads but does not optimize for memory. There is no Basic tier in Flexible Server.

</details>

---

## Question 2 - PgBouncer Port

You enable PgBouncer on your Azure Database for PostgreSQL Flexible Server. Your application currently connects on port 5432. What change is needed to route connections through PgBouncer?

- A) No change needed; PgBouncer transparently intercepts connections on port 5432
- B) Change the connection port to 6432
- C) Change the connection port to 5433
- D) Add `pooling=true` to the connection string

<details>
<summary>Answer</summary>

**B) Change the connection port to 6432**

Built-in PgBouncer in Flexible Server listens on port 6432. Direct PostgreSQL connections use port 5432. PgBouncer does not intercept port 5432 traffic — you must explicitly change your connection string to use port 6432. There is no `pooling=true` parameter for PostgreSQL connection strings.

</details>

---

## Question 3 - PgBouncer Pooling Mode

Your Python application uses prepared statements that persist across multiple transactions within the same connection. You enable PgBouncer with the default pooling mode. What problem will you encounter?

- A) No problem; transaction mode supports prepared statements
- B) Prepared statements will be lost between transactions because the server connection may change
- C) The application will fail to connect entirely
- D) PgBouncer will automatically switch to session mode

<details>
<summary>Answer</summary>

**B) Prepared statements will be lost between transactions because the server connection may change**

In transaction pooling mode (the default), PgBouncer returns the server connection to the pool after each transaction completes. The next transaction may be assigned a different server connection that does not have the prepared statements. To support prepared statements across transactions, switch to session pooling mode, though this reduces pooling efficiency.

</details>

---

## Question 4 - Entra ID Token Scope

You are configuring a Python application to connect to Azure Database for PostgreSQL Flexible Server using Microsoft Entra ID authentication. Which resource scope should you use when requesting the access token?

- A) `https://database.windows.net/.default`
- B) `https://ossrdbms-aad.database.windows.net/.default`
- C) `https://management.azure.com/.default`
- D) `https://postgres.azure.com/.default`

<details>
<summary>Answer</summary>

**B) `https://ossrdbms-aad.database.windows.net/.default`**

The resource scope for Entra ID authentication to Azure Database for PostgreSQL (and MySQL) is `https://ossrdbms-aad.database.windows.net/.default`. Option A is the scope for Azure SQL Database. Option C is the Azure Management API scope. Option D does not exist.

</details>

---

## Question 5 - TLS Configuration

Your security team requires that all PostgreSQL connections verify the server's identity to prevent man-in-the-middle attacks. Which `sslmode` setting should you use?

- A) `require`
- B) `prefer`
- C) `verify-ca`
- D) `verify-full`

<details>
<summary>Answer</summary>

**D) `verify-full`**

`verify-full` both encrypts the connection and verifies the server's certificate against the CA and the hostname, preventing MITM attacks. `verify-ca` verifies the CA but not the hostname. `require` encrypts but performs no certificate verification. `prefer` uses encryption if available but falls back to unencrypted.

</details>

---

## Question 6 - Server Stop/Start

You want to stop your Flexible Server over the weekend to save costs. The server has zone-redundant high availability enabled. What must you do first?

- A) Nothing; you can stop the server directly
- B) Disable high availability, then stop the server
- C) Remove all firewall rules first
- D) Scale down to Burstable tier, then stop

<details>
<summary>Answer</summary>

**B) Disable high availability, then stop the server**

Flexible Server does not allow stopping a server that has high availability enabled. You must first disable HA, then stop the server. When you restart, you can re-enable HA. Firewall rules and tier have no impact on the stop operation (though Burstable does not support HA anyway).

</details>

---

## Question 7 - Storage Configuration

Your PostgreSQL database has grown to 500 GiB of storage. Usage has dropped significantly after a data cleanup, and you now only use 100 GiB. You want to reduce the storage allocation to save costs. What can you do?

- A) Use `az postgres flexible-server update --storage-size 128` to reduce storage
- B) Export the data, delete the server, create a new server with 128 GiB, and import the data
- C) Enable storage auto-shrink in the server parameters
- D) Open a support ticket to reduce storage

<details>
<summary>Answer</summary>

**B) Export the data, delete the server, create a new server with 128 GiB, and import the data**

Storage in Flexible Server can only be increased, never decreased. There is no auto-shrink feature, and support cannot reduce allocated storage. The only way to reduce storage is to create a new server with the desired size and migrate the data. This is a key limitation to consider when planning storage.

</details>

---

## Question 8 - Connection Pooling Architecture

Your application runs 50 instances, each opening 20 connections to PostgreSQL. Without pooling, this requires 1000 concurrent PostgreSQL processes. You enable PgBouncer with a default pool size of 50 in transaction mode. Approximately how many PostgreSQL backend processes will PgBouncer maintain?

- A) 1000 (one per client connection)
- B) 50 (the default pool size)
- C) 250 (50 per application instance, divided by pool ratio)
- D) 100 (two per application instance)

<details>
<summary>Answer</summary>

**B) 50 (the default pool size)**

PgBouncer's `default_pool_size` (default 50) controls the number of server-side connections per user/database pair. In transaction mode, PgBouncer multiplexes all 1000 client connections across these 50 server connections. Between transactions, client connections release the server connection back to the pool. This is the primary benefit of connection pooling.

</details>

---

## Question 9 - Migration Scenario

Your organization runs PostgreSQL 11 on Azure Database for PostgreSQL Single Server. Microsoft has announced the retirement of Single Server. What is your migration path?

- A) Upgrade Single Server to PostgreSQL 16 in-place
- B) Migrate to Azure Database for PostgreSQL Flexible Server
- C) Migrate to Azure SQL Database
- D) Migrate to Cosmos DB for PostgreSQL

<details>
<summary>Answer</summary>

**B) Migrate to Azure Database for PostgreSQL Flexible Server**

Single Server is retired (September 2025). The only supported managed PostgreSQL option in Azure is Flexible Server. In-place upgrades on Single Server are not available beyond version 11. Azure SQL Database is a different engine (SQL Server). Cosmos DB for PostgreSQL (formerly Hyperscale/Citus) is a distributed option but is not the standard migration path — Flexible Server is the direct replacement.

</details>

---

## Question 10 - Firewall Configuration

You configure a firewall rule on your Flexible Server with start IP `0.0.0.0` and end IP `0.0.0.0`. What does this rule allow?

- A) All internet traffic from any IP address
- B) Only traffic from Azure services
- C) No traffic (the rule is invalid)
- D) Only traffic from the Azure portal

<details>
<summary>Answer</summary>

**B) Only traffic from Azure services**

A firewall rule with both start and end IP set to `0.0.0.0` is a special rule that allows connections from Azure services (such as Azure App Service, Azure Functions, or Azure VMs). It does not allow arbitrary internet traffic. This is commonly used to allow Azure-hosted applications to reach the database without specifying individual IPs.

</details>
```

### Step 1.5 — Write `03-postgresql-vector-search/01-postgresql-fundamentals/hands-on-lab.md`

- [ ] Create `03-postgresql-vector-search/01-postgresql-fundamentals/hands-on-lab.md`

```markdown
# Hands-On Labs - PostgreSQL Fundamentals

## Prerequisites

- An active Azure subscription
- Azure CLI installed and configured (`az login`)
- psql client installed (or use Azure Cloud Shell)
- Python 3.10+ with pip
- A terminal (bash or zsh)

### Initial Setup

```bash
# Set variables used across all labs
RESOURCE_GROUP="ai200-postgresql-lab"
LOCATION="eastus"
SERVER_NAME="ai200pg$RANDOM"
ADMIN_USER="pgadmin"
ADMIN_PASSWORD="P@ssw0rd$(date +%s | tail -c 5)!"
DB_NAME="vectordb"

# Create the resource group
az group create --name $RESOURCE_GROUP --location $LOCATION
```

**Expected output:**
```json
{
  "id": "/subscriptions/.../resourceGroups/ai200-postgresql-lab",
  "location": "eastus",
  "name": "ai200-postgresql-lab",
  "properties": {
    "provisioningState": "Succeeded"
  }
}
```

---

## Lab 1: Provision a Flexible Server

### Objective

Create an Azure Database for PostgreSQL Flexible Server, configure firewall rules, and verify connectivity.

### Step 1.1: Create the Flexible Server

```bash
az postgres flexible-server create \
  --resource-group $RESOURCE_GROUP \
  --name $SERVER_NAME \
  --location $LOCATION \
  --tier Burstable \
  --sku-name Standard_B1ms \
  --storage-size 32 \
  --version 16 \
  --admin-user $ADMIN_USER \
  --admin-password "$ADMIN_PASSWORD" \
  --public-access 0.0.0.0 \
  --yes
```

**Expected output (truncated):**
```json
{
  "administratorLogin": "pgadmin",
  "fullyQualifiedDomainName": "ai200pg12345.postgres.database.azure.com",
  "location": "eastus",
  "name": "ai200pg12345",
  "sku": {
    "name": "Standard_B1ms",
    "tier": "Burstable"
  },
  "state": "Ready",
  "version": "16"
}
```

### Step 1.2: Add Your Client IP to Firewall

```bash
# Get your public IP
MY_IP=$(curl -s ifconfig.me)
echo "Your IP: $MY_IP"

# Add firewall rule for your IP
az postgres flexible-server firewall-rule create \
  --resource-group $RESOURCE_GROUP \
  --name $SERVER_NAME \
  --rule-name AllowMyIP \
  --start-ip-address $MY_IP \
  --end-ip-address $MY_IP
```

### Step 1.3: Create a Database

```bash
az postgres flexible-server db create \
  --resource-group $RESOURCE_GROUP \
  --server-name $SERVER_NAME \
  --database-name $DB_NAME

# List databases
az postgres flexible-server db list \
  --resource-group $RESOURCE_GROUP \
  --server-name $SERVER_NAME \
  --output table
```

**Expected output:**
```
Name       Charset    Collation
---------  ---------  -----------
postgres   UTF8       en_US.utf8
vectordb   UTF8       en_US.utf8
azure_sys  UTF8       en_US.utf8
```

### Step 1.4: Connect with psql

```bash
psql "host=$SERVER_NAME.postgres.database.azure.com \
  port=5432 dbname=$DB_NAME user=$ADMIN_USER \
  password=$ADMIN_PASSWORD sslmode=require"
```

Once connected, run:

```sql
-- Verify connection
SELECT version();

-- Check SSL status
SHOW ssl;
SELECT ssl FROM pg_stat_ssl WHERE pid = pg_backend_pid();

-- List installed extensions
SELECT * FROM pg_available_extensions WHERE name IN ('pgvector', 'pg_stat_statements') ORDER BY name;
```

**Expected output:**
```
                                                   version
--------------------------------------------------------------------------------------------------------------
 PostgreSQL 16.x on x86_64-pc-linux-gnu, compiled by gcc ...

 ssl
-----
 on

 ssl
-----
 t

 name               | default_version | installed_version | comment
--------------------+-----------------+-------------------+----------------------------------
 pg_stat_statements | 1.10            |                   | track planning and execution ...
 pgvector           | 0.7.4           |                   | vector data type and ivfflat ...
```

Type `\q` to exit psql.

---

## Lab 2: Enable and Test PgBouncer

### Objective

Enable the built-in PgBouncer connection pooler and compare direct vs pooled connections.

### Step 2.1: Enable PgBouncer

```bash
# Enable PgBouncer
az postgres flexible-server parameter set \
  --resource-group $RESOURCE_GROUP \
  --server-name $SERVER_NAME \
  --name pgbouncer.enabled \
  --value true

# Verify PgBouncer is enabled
az postgres flexible-server parameter show \
  --resource-group $RESOURCE_GROUP \
  --server-name $SERVER_NAME \
  --name pgbouncer.enabled \
  --query value --output tsv
```

**Expected output:**
```
true
```

### Step 2.2: Connect Through PgBouncer

```bash
# Connect through PgBouncer on port 6432
psql "host=$SERVER_NAME.postgres.database.azure.com \
  port=6432 dbname=$DB_NAME user=$ADMIN_USER \
  password=$ADMIN_PASSWORD sslmode=require"
```

Once connected:

```sql
-- Verify you are connected through PgBouncer
SHOW server_version;

-- Check the port (should show 6432 in your connection)
-- PgBouncer transparently routes to PostgreSQL on the backend
SELECT inet_server_port();
```

### Step 2.3: Check PgBouncer Configuration

```bash
# Check pool mode
az postgres flexible-server parameter show \
  --resource-group $RESOURCE_GROUP \
  --server-name $SERVER_NAME \
  --name pgbouncer.pool_mode \
  --query value --output tsv

# Check default pool size
az postgres flexible-server parameter show \
  --resource-group $RESOURCE_GROUP \
  --server-name $SERVER_NAME \
  --name pgbouncer.default_pool_size \
  --query value --output tsv
```

**Expected output:**
```
transaction
50
```

---

## Lab 3: Python psycopg Integration

### Objective

Connect to PostgreSQL from Python using psycopg, perform CRUD operations, and demonstrate connection pooling.

### Step 3.1: Install Python Dependencies

```bash
pip install "psycopg[binary]" psycopg_pool
```

### Step 3.2: Create and Run the Python Script

Create a file named `pg_fundamentals.py`:

```python
import psycopg

# Connection string — replace with your server details
CONNINFO = (
    f"host={SERVER_NAME}.postgres.database.azure.com "
    f"port=6432 dbname=vectordb user={ADMIN_USER} "
    f"password={ADMIN_PASSWORD} sslmode=require"
)

def main():
    with psycopg.connect(CONNINFO) as conn:
        conn.autocommit = True

        with conn.cursor() as cur:
            # Create a table
            cur.execute("""
                CREATE TABLE IF NOT EXISTS documents (
                    id SERIAL PRIMARY KEY,
                    title VARCHAR(255) NOT NULL,
                    content TEXT,
                    metadata JSONB DEFAULT '{}'::jsonb,
                    created_at TIMESTAMPTZ DEFAULT NOW()
                )
            """)
            print("Table 'documents' created.")

            # Insert rows
            docs = [
                ("Azure AI Services", "Overview of Azure AI...", '{"category": "ai"}'),
                ("PostgreSQL Basics", "Getting started with...", '{"category": "database"}'),
                ("Vector Search", "Similarity search using...", '{"category": "ai"}'),
            ]
            cur.executemany(
                "INSERT INTO documents (title, content, metadata) VALUES (%s, %s, %s)",
                docs
            )
            print(f"Inserted {len(docs)} documents.")

            # Query with JSONB filter
            cur.execute(
                "SELECT id, title FROM documents WHERE metadata @> %s ORDER BY id",
                ('{"category": "ai"}',)
            )
            rows = cur.fetchall()
            print(f"\nDocuments in 'ai' category ({len(rows)} results):")
            for row in rows:
                print(f"  id={row[0]}, title={row[1]}")

            # Update a row
            cur.execute(
                "UPDATE documents SET metadata = metadata || %s WHERE id = %s",
                ('{"reviewed": true}', 1)
            )
            print("\nUpdated document id=1 with reviewed=true.")

            # Verify update
            cur.execute("SELECT id, title, metadata FROM documents WHERE id = 1")
            row = cur.fetchone()
            print(f"  id={row[0]}, title={row[1]}, metadata={row[2]}")

            # Delete a row
            cur.execute("DELETE FROM documents WHERE id = 3 RETURNING id, title")
            deleted = cur.fetchone()
            print(f"\nDeleted: id={deleted[0]}, title={deleted[1]}")

            # Final count
            cur.execute("SELECT count(*) FROM documents")
            count = cur.fetchone()[0]
            print(f"\nRemaining documents: {count}")

if __name__ == "__main__":
    main()
```

Run the script:

```bash
# Set environment variables for the connection
export SERVER_NAME="ai200pg12345"  # Use your actual server name
export ADMIN_USER="pgadmin"
export ADMIN_PASSWORD="your-password-here"

python pg_fundamentals.py
```

**Expected output:**
```
Table 'documents' created.
Inserted 3 documents.

Documents in 'ai' category (2 results):
  id=1, title=Azure AI Services
  id=3, title=Vector Search

Updated document id=1 with reviewed=true.
  id=1, title=Azure AI Services, metadata={'category': 'ai', 'reviewed': True}

Deleted: id=3, title=Vector Search

Remaining documents: 2
```

---

## Cleanup

```bash
# Delete the entire resource group
az group delete --name $RESOURCE_GROUP --yes --no-wait

echo "Cleanup initiated. Resource group deletion runs in the background."
```

**Expected output:**
```
Cleanup initiated. Resource group deletion runs in the background.
```

---

## Lab Summary

| Lab | Key Skills Practiced |
|-----|---------------------|
| Lab 1 | Flexible Server provisioning, firewall rules, psql connectivity, SSL verification |
| Lab 2 | PgBouncer enablement, pooled vs direct connections, pool configuration |
| Lab 3 | Python psycopg CRUD operations, JSONB queries, parameterized queries |
```

### Step 1.6 — Create `03-postgresql-vector-search/01-postgresql-fundamentals/code-examples/pg_fundamentals.py`

- [ ] Create `03-postgresql-vector-search/01-postgresql-fundamentals/code-examples/pg_fundamentals.py`

```python
# =============================================================================
# PostgreSQL Fundamentals - Python psycopg Examples
# pip install: psycopg[binary] psycopg_pool azure-identity
# =============================================================================

import os
import psycopg
from psycopg.rows import dict_row
from psycopg_pool import ConnectionPool


# =============================================================================
# Example 1: Basic Connection and CRUD Operations
# =============================================================================
def basic_crud():
    """Demonstrate basic connection and CRUD operations with psycopg."""
    conninfo = (
        "host=myserver.postgres.database.azure.com "
        "port=6432 dbname=vectordb user=adminuser "
        "password=secret sslmode=require"
    )

    with psycopg.connect(conninfo) as conn:
        conn.autocommit = True

        with conn.cursor() as cur:
            # CREATE table
            cur.execute("""
                CREATE TABLE IF NOT EXISTS documents (
                    id SERIAL PRIMARY KEY,
                    title VARCHAR(255) NOT NULL,
                    content TEXT,
                    metadata JSONB DEFAULT '{}'::jsonb,
                    created_at TIMESTAMPTZ DEFAULT NOW()
                )
            """)

            # INSERT with RETURNING
            cur.execute(
                """INSERT INTO documents (title, content, metadata)
                   VALUES (%s, %s, %s) RETURNING id, created_at""",
                ("AI Overview", "Introduction to AI...", '{"category": "ai"}')
            )
            row = cur.fetchone()
            print(f"Inserted document id={row[0]}, created_at={row[1]}")

            # SELECT with JSONB containment operator
            cur.execute(
                "SELECT id, title FROM documents WHERE metadata @> %s",
                ('{"category": "ai"}',)
            )
            for row in cur.fetchall():
                print(f"  id={row[0]}, title={row[1]}")

            # UPDATE with JSONB merge
            cur.execute(
                "UPDATE documents SET metadata = metadata || %s WHERE id = %s",
                ('{"reviewed": true}', row[0])
            )

            # UPSERT (INSERT ... ON CONFLICT)
            cur.execute("""
                INSERT INTO documents (id, title, content)
                VALUES (%s, %s, %s)
                ON CONFLICT (id) DO UPDATE
                SET content = EXCLUDED.content,
                    metadata = documents.metadata || '{"updated": true}'::jsonb
            """, (1, "AI Overview", "Updated introduction to AI..."))

            # DELETE with RETURNING
            cur.execute(
                "DELETE FROM documents WHERE id = %s RETURNING title",
                (1,)
            )
            deleted = cur.fetchone()
            if deleted:
                print(f"Deleted: {deleted[0]}")


# =============================================================================
# Example 2: Dictionary Row Factory
# =============================================================================
def dict_row_example():
    """Use dict_row factory for named column access."""
    conninfo = (
        "host=myserver.postgres.database.azure.com "
        "port=6432 dbname=vectordb user=adminuser "
        "password=secret sslmode=require"
    )

    with psycopg.connect(conninfo, row_factory=dict_row) as conn:
        with conn.cursor() as cur:
            cur.execute("SELECT id, title, metadata FROM documents LIMIT 5")
            for row in cur.fetchall():
                # Access columns by name instead of index
                print(f"ID: {row['id']}, Title: {row['title']}")
                print(f"  Category: {row['metadata'].get('category', 'unknown')}")


# =============================================================================
# Example 3: Connection Pooling with psycopg_pool
# =============================================================================
def connection_pool_example():
    """Demonstrate application-level connection pooling."""
    conninfo = (
        "host=myserver.postgres.database.azure.com "
        "port=6432 dbname=vectordb user=adminuser "
        "password=secret sslmode=require"
    )

    # Create a connection pool
    # min_size: connections to keep open at all times
    # max_size: maximum connections allowed
    # max_idle: close idle connections after this many seconds
    pool = ConnectionPool(
        conninfo=conninfo,
        min_size=5,
        max_size=20,
        max_idle=300,
    )

    # Use connections from the pool
    # The context manager returns the connection to the pool when done
    with pool.connection() as conn:
        with conn.cursor() as cur:
            cur.execute("SELECT count(*) FROM documents")
            count = cur.fetchone()[0]
            print(f"Document count: {count}")

    # Pool stats
    stats = pool.get_stats()
    print(f"Pool size: {stats['pool_size']}")
    print(f"Pool available: {stats['pool_available']}")
    print(f"Requests waiting: {stats['requests_waiting']}")

    # Always close the pool when the application shuts down
    pool.close()


# =============================================================================
# Example 4: Entra ID Authentication
# =============================================================================
def entra_id_connection():
    """Connect using Microsoft Entra ID token authentication."""
    from azure.identity import DefaultAzureCredential

    # Get an access token for PostgreSQL
    credential = DefaultAzureCredential()
    token = credential.get_token(
        "https://ossrdbms-aad.database.windows.net/.default"
    )

    # Use the token as the password
    with psycopg.connect(
        host="myserver.postgres.database.azure.com",
        port=5432,
        dbname="vectordb",
        user="user@domain.com",
        password=token.token,
        sslmode="require",
    ) as conn:
        with conn.cursor() as cur:
            cur.execute("SELECT current_user, inet_server_port()")
            row = cur.fetchone()
            print(f"Connected as: {row[0]}, port: {row[1]}")


# =============================================================================
# Example 5: Batch Operations and COPY
# =============================================================================
def batch_operations():
    """Demonstrate efficient bulk data loading."""
    conninfo = (
        "host=myserver.postgres.database.azure.com "
        "port=6432 dbname=vectordb user=adminuser "
        "password=secret sslmode=require"
    )

    with psycopg.connect(conninfo) as conn:
        conn.autocommit = True

        with conn.cursor() as cur:
            # executemany for moderate-size inserts
            data = [
                (f"Document {i}", f"Content for document {i}")
                for i in range(100)
            ]
            cur.executemany(
                "INSERT INTO documents (title, content) VALUES (%s, %s)",
                data,
            )
            print(f"Inserted {len(data)} rows with executemany.")

            # COPY for high-performance bulk loading
            # COPY is significantly faster than INSERT for large datasets
            with cur.copy(
                "COPY documents (title, content) FROM STDIN"
            ) as copy:
                for i in range(100, 200):
                    copy.write_row((f"Document {i}", f"Content {i}"))
            print("Loaded 100 rows with COPY.")

            # Verify total count
            cur.execute("SELECT count(*) FROM documents")
            print(f"Total documents: {cur.fetchone()[0]}")


# =============================================================================
# Example 6: Async Connection
# =============================================================================
async def async_example():
    """Demonstrate async connection with psycopg."""
    conninfo = (
        "host=myserver.postgres.database.azure.com "
        "port=6432 dbname=vectordb user=adminuser "
        "password=secret sslmode=require"
    )

    async with await psycopg.AsyncConnection.connect(conninfo) as conn:
        async with conn.cursor() as cur:
            await cur.execute("SELECT id, title FROM documents LIMIT 5")
            rows = await cur.fetchall()
            for row in rows:
                print(f"id={row[0]}, title={row[1]}")


if __name__ == "__main__":
    print("=== Example 1: Basic CRUD ===")
    basic_crud()

    print("\n=== Example 2: Dict Rows ===")
    dict_row_example()

    print("\n=== Example 3: Connection Pool ===")
    connection_pool_example()

    # Uncomment to run Entra ID example (requires Azure credentials)
    # print("\n=== Example 4: Entra ID Auth ===")
    # entra_id_connection()

    print("\n=== Example 5: Batch Operations ===")
    batch_operations()

    # Uncomment to run async example
    # import asyncio
    # print("\n=== Example 6: Async ===")
    # asyncio.run(async_example())
```

### Step 1.7 — Commit PostgreSQL Fundamentals

- [ ] Stage and commit all files in `03-postgresql-vector-search/01-postgresql-fundamentals/`:

```bash
git add 03-postgresql-vector-search/01-postgresql-fundamentals/
git commit -m "Add PostgreSQL Fundamentals study content (AI-200 Chunk 3)

Complete 5-file treatment for the first PostgreSQL topic covering
Flexible Server provisioning, Entra ID auth, TLS, PgBouncer connection
pooling, SQL operations, and Python psycopg integration."
```

---

## Task Block 2: pgvector Embeddings

### Step 2.1 — Write `03-postgresql-vector-search/02-pgvector-embeddings/README.md`

- [ ] Replace the placeholder README at `03-postgresql-vector-search/02-pgvector-embeddings/README.md`

```markdown
# pgvector Embeddings

## Learning Path 3: PostgreSQL Vector Search

### Overview

This module covers the pgvector extension for PostgreSQL — the open-source extension that adds vector data types and similarity search to PostgreSQL. You must understand how to install and configure pgvector, generate embeddings with Azure OpenAI, store embeddings in vector columns, perform similarity searches using different distance metrics, and compare cosine similarity, L2 distance, and inner product.

### Learning Objectives

After completing this module, you should be able to:

- Install and configure the pgvector extension on Flexible Server
- Generate text embeddings using Azure OpenAI
- Create tables with vector columns and store embeddings
- Perform similarity search using cosine distance, L2 distance, and inner product
- Choose the appropriate distance metric for a given use case
- Query embeddings with filtering and ordering

### Exam Relevance

This topic falls under **"Implement vector search solutions"** within the AI-200 data tier. Expect 2-4 questions covering:

- pgvector extension setup and vector column syntax
- Distance operators (`<=>`, `<->`, `<#>`) and when to use each
- Embedding dimensions and model selection
- Combining vector search with SQL WHERE clauses

### Microsoft Learn Resources

| Resource | Link |
|----------|------|
| pgvector extension overview | https://learn.microsoft.com/en-us/azure/postgresql/flexible-server/how-to-use-pgvector |
| Generate embeddings with Azure OpenAI | https://learn.microsoft.com/en-us/azure/postgresql/flexible-server/generative-ai-azure-openai |
| Integrate Azure Database for PostgreSQL with Azure OpenAI | https://learn.microsoft.com/en-us/azure/postgresql/flexible-server/generative-ai-azure-overview |

### Study Materials in This Module

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes for pgvector embeddings |
| [cheat-sheet.md](cheat-sheet.md) | Distance operators, vector SQL syntax, gotchas |
| [practice-questions.md](practice-questions.md) | 10 exam-style practice questions with explanations |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step labs: install pgvector, generate and store embeddings, run queries |
| [code-examples/](code-examples/) | Python pgvector + Azure OpenAI examples |
```

### Step 2.2 — Write `03-postgresql-vector-search/02-pgvector-embeddings/notes.md`

- [ ] Create `03-postgresql-vector-search/02-pgvector-embeddings/notes.md`

```markdown
# pgvector Embeddings - Study Notes

## 1. pgvector Extension Overview

### What is pgvector?

pgvector is an open-source PostgreSQL extension that adds support for vector data types, distance calculations, and approximate nearest neighbor (ANN) search. It enables PostgreSQL to function as a vector database for AI/ML workloads without requiring a separate vector search service.

### Why pgvector on Flexible Server?

| Advantage | Description |
|-----------|-------------|
| **Unified data store** | Vectors and relational data in the same database |
| **SQL integration** | Vector search combined with WHERE clauses, JOINs, aggregations |
| **Transactional** | Vector operations participate in ACID transactions |
| **No additional service** | No separate vector database to manage and pay for |
| **Familiar tooling** | Standard PostgreSQL clients, ORMs, and monitoring |

**Exam tip:** pgvector's key differentiator from dedicated vector databases (like Azure AI Search) is that it keeps vectors alongside relational data in a single transactional store. This simplifies architectures that need both structured queries and similarity search.

### pgvector Capabilities

| Feature | Support |
|---------|---------|
| Vector dimensions | Up to 2000 |
| Distance metrics | Cosine, L2 (Euclidean), Inner product |
| Index types | IVFFlat, HNSW |
| Exact search | Yes (sequential scan) |
| Approximate search | Yes (with indexes) |
| Filtering | Standard SQL WHERE with vector search |
| Half-precision vectors | Yes (`halfvec` type, pgvector 0.7+) |
| Sparse vectors | Yes (`sparsevec` type, pgvector 0.7+) |

---

## 2. Installing and Configuring pgvector

### Enabling the Extension

pgvector is pre-installed on Azure Database for PostgreSQL Flexible Server. You only need to create the extension in your database.

```sql
-- Create the pgvector extension
CREATE EXTENSION IF NOT EXISTS vector;

-- Verify installation
SELECT extname, extversion FROM pg_extension WHERE extname = 'vector';
```

**Expected output:**
```
 extname | extversion
---------+------------
 vector  | 0.7.4
```

### Allowlisting the Extension

On Flexible Server, pgvector must be on the allowlist of shared preloaded libraries:

```bash
# Add pgvector to the shared preload libraries allowlist
az postgres flexible-server parameter set \
  --resource-group myRG --server-name myserver \
  --name azure.extensions --value vector
```

**Exam tip:** You must add `vector` to the `azure.extensions` server parameter before you can run `CREATE EXTENSION vector`. This is an Azure-specific requirement — not needed on self-hosted PostgreSQL.

---

## 3. Vector Data Type

### Creating Vector Columns

```sql
-- Create a table with a vector column
-- The dimension (1536) must match your embedding model's output
CREATE TABLE embeddings (
    id SERIAL PRIMARY KEY,
    content TEXT NOT NULL,
    embedding vector(1536)  -- 1536 dimensions for text-embedding-ada-002
);

-- For text-embedding-3-small (default 1536, configurable)
CREATE TABLE embeddings_v3 (
    id SERIAL PRIMARY KEY,
    content TEXT NOT NULL,
    embedding vector(1536)
);

-- For text-embedding-3-large (default 3072, configurable)
CREATE TABLE embeddings_large (
    id SERIAL PRIMARY KEY,
    content TEXT NOT NULL,
    embedding vector(3072)
);
```

### Common Embedding Model Dimensions

| Model | Default Dimensions | Configurable | Provider |
|-------|-------------------|-------------|----------|
| text-embedding-ada-002 | 1536 | No | Azure OpenAI |
| text-embedding-3-small | 1536 | Yes (down to 256) | Azure OpenAI |
| text-embedding-3-large | 3072 | Yes (down to 256) | Azure OpenAI |

**Exam tip:** text-embedding-3-small and text-embedding-3-large support Matryoshka truncation — you can reduce dimensions to save storage and improve speed while maintaining reasonable quality. text-embedding-ada-002 is fixed at 1536 dimensions.

### Inserting Vectors

```sql
-- Insert a vector (as a string representation)
INSERT INTO embeddings (content, embedding)
VALUES ('Hello world', '[0.1, 0.2, 0.3, ...]');  -- 1536 values

-- Insert from a Python-generated embedding
-- (typically done via psycopg with the pgvector Python package)
```

### Vector Operations

```sql
-- Get the dimensions of a vector
SELECT vector_dims(embedding) FROM embeddings LIMIT 1;

-- Get the L2 norm of a vector
SELECT vector_norm(embedding) FROM embeddings LIMIT 1;
```

---

## 4. Embedding Generation with Azure OpenAI

### Setting Up Azure OpenAI

```bash
# Create an Azure OpenAI resource
az cognitiveservices account create \
  --resource-group myRG \
  --name myopenai \
  --kind OpenAI \
  --sku S0 \
  --location eastus

# Deploy an embedding model
az cognitiveservices account deployment create \
  --resource-group myRG \
  --name myopenai \
  --deployment-name text-embedding-3-small \
  --model-name text-embedding-3-small \
  --model-version "1" \
  --model-format OpenAI \
  --sku-capacity 120 \
  --sku-name Standard
```

### Generating Embeddings in Python

```python
from openai import AzureOpenAI

client = AzureOpenAI(
    azure_endpoint="https://myopenai.openai.azure.com/",
    api_key="your-api-key",
    api_version="2024-02-01"
)

# Generate an embedding for a single text
response = client.embeddings.create(
    input="Azure Database for PostgreSQL supports vector search",
    model="text-embedding-3-small"
)

embedding = response.data[0].embedding  # List of 1536 floats
print(f"Dimensions: {len(embedding)}")
print(f"First 5 values: {embedding[:5]}")

# Batch embedding generation (up to 2048 inputs per request)
texts = [
    "PostgreSQL is a relational database",
    "pgvector enables similarity search",
    "Azure OpenAI generates embeddings"
]
response = client.embeddings.create(
    input=texts,
    model="text-embedding-3-small"
)

for i, item in enumerate(response.data):
    print(f"Text {i}: {len(item.embedding)} dimensions")
```

**Exam tip:** Batch embedding requests are more efficient than single requests. Azure OpenAI supports up to 2048 inputs per embedding request. Each input can be up to 8191 tokens for text-embedding-3-small.

### Reduced Dimensions (Matryoshka Embeddings)

```python
# Generate a reduced-dimension embedding (text-embedding-3-small only)
response = client.embeddings.create(
    input="Sample text",
    model="text-embedding-3-small",
    dimensions=512  # Reduce from 1536 to 512
)

embedding = response.data[0].embedding
print(f"Dimensions: {len(embedding)}")  # 512
```

---

## 5. Similarity Search

### Distance Metrics and Operators

| Metric | Operator | Order | Description | Use Case |
|--------|----------|-------|-------------|----------|
| **L2 (Euclidean)** | `<->` | ASC (smaller = closer) | Straight-line distance between vectors | General purpose, image similarity |
| **Cosine** | `<=>` | ASC (smaller = closer) | 1 - cosine similarity; measures angle | Text similarity (most common) |
| **Inner Product** | `<#>` | ASC (smaller = closer)* | Negative inner product | Normalized vectors, maximum inner product search |

*pgvector returns the negative inner product so that ORDER BY ASC returns the most similar results first.

**Exam tip:** For text embeddings from OpenAI, use cosine distance (`<=>`). OpenAI embeddings are normalized, so cosine distance and inner product produce equivalent rankings — but cosine is the conventional choice for text similarity.

### Similarity Search Queries

```sql
-- Find the 5 most similar documents using cosine distance
SELECT id, content, embedding <=> '[0.1, 0.2, ...]' AS distance
FROM embeddings
ORDER BY embedding <=> '[0.1, 0.2, ...]'
LIMIT 5;

-- Find the 5 most similar using L2 distance
SELECT id, content, embedding <-> '[0.1, 0.2, ...]' AS distance
FROM embeddings
ORDER BY embedding <-> '[0.1, 0.2, ...]'
LIMIT 5;

-- Find the 5 most similar using (negative) inner product
SELECT id, content, (embedding <#> '[0.1, 0.2, ...]') * -1 AS similarity
FROM embeddings
ORDER BY embedding <#> '[0.1, 0.2, ...]'
LIMIT 5;
```

### Combining Vector Search with SQL Filters

```sql
-- Vector search with a WHERE clause
SELECT id, content, embedding <=> $1 AS distance
FROM embeddings
WHERE metadata @> '{"category": "database"}'
ORDER BY embedding <=> $1
LIMIT 10;

-- Vector search with a date filter
SELECT id, content, embedding <=> $1 AS distance
FROM embeddings
WHERE created_at > NOW() - INTERVAL '7 days'
ORDER BY embedding <=> $1
LIMIT 10;

-- Vector search with a distance threshold
SELECT id, content, embedding <=> $1 AS distance
FROM embeddings
WHERE embedding <=> $1 < 0.3  -- Only results with cosine distance < 0.3
ORDER BY embedding <=> $1
LIMIT 10;
```

**Exam tip:** pgvector's ability to combine vector search with standard SQL WHERE clauses is a key advantage over dedicated vector databases. The WHERE clause is evaluated alongside or before the vector search, depending on the query planner.

---

## 6. Distance Metrics Comparison

### When to Use Each Metric

| Metric | Best For | Characteristics |
|--------|----------|-----------------|
| **Cosine** (`<=>`) | Text embeddings, normalized vectors | Measures angle; insensitive to vector magnitude |
| **L2 / Euclidean** (`<->`) | Image embeddings, spatial data | Measures absolute distance; sensitive to magnitude |
| **Inner Product** (`<#>`) | Recommendation systems, pre-normalized vectors | Equivalent to cosine for normalized vectors |

### Practical Comparison

```sql
-- Compare all three metrics for the same query vector
SELECT
    id,
    content,
    embedding <=> $1 AS cosine_distance,
    embedding <-> $1 AS l2_distance,
    (embedding <#> $1) * -1 AS inner_product_similarity
FROM embeddings
ORDER BY embedding <=> $1
LIMIT 5;
```

### Normalization and Metric Choice

- **OpenAI embeddings** are unit-normalized (magnitude = 1), so cosine and inner product produce the same ranking
- **Non-normalized embeddings** (e.g., some image models) may produce different rankings — cosine is generally safer because it ignores magnitude
- **L2 distance** is sensitive to magnitude and produces different rankings than cosine for non-normalized vectors

**Exam tip:** If a question says "embeddings are normalized," cosine distance and inner product are interchangeable. If embeddings are NOT normalized, cosine distance is preferred because it focuses on direction rather than magnitude.

---

## 7. Storing and Querying Embeddings (Full Workflow)

### End-to-End Python Example

```python
import psycopg
from openai import AzureOpenAI

# 1. Generate embeddings
openai_client = AzureOpenAI(
    azure_endpoint="https://myopenai.openai.azure.com/",
    api_key="key",
    api_version="2024-02-01"
)

def get_embedding(text: str) -> list[float]:
    response = openai_client.embeddings.create(
        input=text, model="text-embedding-3-small"
    )
    return response.data[0].embedding

# 2. Store embeddings
with psycopg.connect(conninfo) as conn:
    conn.autocommit = True
    with conn.cursor() as cur:
        text = "Azure PostgreSQL supports vector search"
        embedding = get_embedding(text)

        cur.execute(
            "INSERT INTO embeddings (content, embedding) VALUES (%s, %s)",
            (text, str(embedding))
        )

# 3. Query by similarity
with psycopg.connect(conninfo) as conn:
    with conn.cursor() as cur:
        query = "vector database for AI"
        query_embedding = get_embedding(query)

        cur.execute("""
            SELECT id, content, embedding <=> %s AS distance
            FROM embeddings
            ORDER BY embedding <=> %s
            LIMIT 5
        """, (str(query_embedding), str(query_embedding)))

        for row in cur.fetchall():
            print(f"id={row[0]}, distance={row[2]:.4f}, content={row[1]}")
```

**Exam tip:** The query embedding must be generated with the same model and dimensions as the stored embeddings. Mixing models (e.g., querying ada-002 embeddings with text-embedding-3-small vectors) produces meaningless results.
```

### Step 2.3 — Write `03-postgresql-vector-search/02-pgvector-embeddings/cheat-sheet.md`

- [ ] Create `03-postgresql-vector-search/02-pgvector-embeddings/cheat-sheet.md`

```markdown
# Cheat Sheet - pgvector Embeddings

## pgvector Setup Commands

```sql
-- Enable the extension (must be in azure.extensions allowlist first)
CREATE EXTENSION IF NOT EXISTS vector;

-- Check version
SELECT extversion FROM pg_extension WHERE extname = 'vector';

-- Drop the extension (rarely needed)
DROP EXTENSION vector;
```

```bash
# Allowlist pgvector on Flexible Server
az postgres flexible-server parameter set \
  --resource-group myRG --server-name myserver \
  --name azure.extensions --value vector
```

## Vector Column Syntax

```sql
-- Create a table with a vector column
CREATE TABLE items (
    id SERIAL PRIMARY KEY,
    content TEXT,
    embedding vector(1536)   -- fixed dimension
);

-- Add a vector column to an existing table
ALTER TABLE items ADD COLUMN embedding vector(1536);

-- Half-precision vectors (pgvector 0.7+, saves 50% storage)
CREATE TABLE items_half (
    id SERIAL PRIMARY KEY,
    embedding halfvec(1536)
);
```

## Distance Operators

| Operator | Metric | Meaning | Sort Order |
|----------|--------|---------|-----------|
| `<->` | L2 (Euclidean) | Smaller = more similar | ASC |
| `<=>` | Cosine | Smaller = more similar | ASC |
| `<#>` | Inner Product (negative) | Smaller = more similar | ASC |

```sql
-- Cosine distance (most common for text)
SELECT * FROM items ORDER BY embedding <=> '[0.1,0.2,...]' LIMIT 5;

-- L2 distance
SELECT * FROM items ORDER BY embedding <-> '[0.1,0.2,...]' LIMIT 5;

-- Inner product (negative; multiply by -1 for actual similarity)
SELECT * FROM items ORDER BY embedding <#> '[0.1,0.2,...]' LIMIT 5;
```

## Common Query Patterns

```sql
-- Basic similarity search
SELECT id, content, embedding <=> $1 AS distance
FROM items ORDER BY embedding <=> $1 LIMIT 10;

-- With metadata filter
SELECT id, content, embedding <=> $1 AS distance
FROM items
WHERE metadata @> '{"category": "ai"}'
ORDER BY embedding <=> $1 LIMIT 10;

-- With distance threshold
SELECT id, content, embedding <=> $1 AS distance
FROM items
WHERE embedding <=> $1 < 0.3
ORDER BY embedding <=> $1 LIMIT 10;

-- With date range
SELECT id, content, embedding <=> $1 AS distance
FROM items
WHERE created_at BETWEEN '2024-01-01' AND '2024-12-31'
ORDER BY embedding <=> $1 LIMIT 10;

-- Get vector dimensions
SELECT vector_dims(embedding) FROM items LIMIT 1;

-- Get vector L2 norm
SELECT vector_norm(embedding) FROM items LIMIT 1;
```

## Azure OpenAI Embedding Models

| Model | Dimensions | Configurable | Max Tokens | Notes |
|-------|-----------|-------------|------------|-------|
| text-embedding-ada-002 | 1536 | No | 8191 | Legacy |
| text-embedding-3-small | 1536 (default) | Yes (256–1536) | 8191 | Recommended |
| text-embedding-3-large | 3072 (default) | Yes (256–3072) | 8191 | Highest quality |

## Python Snippets

```python
# pip install openai psycopg[binary] pgvector

# Generate embedding
from openai import AzureOpenAI
client = AzureOpenAI(azure_endpoint="...", api_key="...", api_version="2024-02-01")
resp = client.embeddings.create(input="text", model="text-embedding-3-small")
emb = resp.data[0].embedding  # list[float], len=1536

# Reduced dimensions (Matryoshka)
resp = client.embeddings.create(input="text", model="text-embedding-3-small", dimensions=512)

# Batch embeddings (up to 2048 inputs)
resp = client.embeddings.create(input=["text1", "text2", "text3"], model="text-embedding-3-small")
embeddings = [item.embedding for item in resp.data]

# Store embedding with psycopg
import psycopg
with psycopg.connect(conninfo) as conn:
    conn.execute(
        "INSERT INTO items (content, embedding) VALUES (%s, %s)",
        ("text", str(emb))
    )

# Query by similarity
with psycopg.connect(conninfo) as conn:
    cur = conn.execute(
        "SELECT id, content, embedding <=> %s AS dist FROM items ORDER BY embedding <=> %s LIMIT 5",
        (str(query_emb), str(query_emb))
    )
    for row in cur.fetchall():
        print(row)

# Using pgvector Python package for cleaner vector handling
from pgvector.psycopg import register_vector
with psycopg.connect(conninfo) as conn:
    register_vector(conn)
    conn.execute(
        "INSERT INTO items (content, embedding) VALUES (%s, %s)",
        ("text", emb)  # pass list directly, no str() needed
    )
```

---

## Important Defaults and Limits

| Setting | Value |
|---------|-------|
| Maximum vector dimensions | 2000 |
| Default index type (no index) | Exact search (sequential scan) |
| Embedding token limit (text-embedding-3-small) | 8191 tokens |
| Batch embedding limit | 2048 inputs per request |
| halfvec storage savings | ~50% vs vector |

---

## Common Exam Gotchas

1. **`<=>` is cosine distance, not cosine similarity.** Cosine similarity = 1 - cosine distance. ORDER BY ASC gives most similar first.
2. **`<#>` returns negative inner product.** Multiply by -1 to get actual inner product. ORDER BY ASC gives most similar first.
3. **All three operators sort ASC** for most similar. No need to use DESC.
4. **Vector dimensions are fixed per column.** You cannot mix 1536-dim and 3072-dim vectors in the same column.
5. **Query and stored embeddings must use the same model.** Mixing models produces garbage results.
6. **Without an index, pgvector does exact (sequential) search.** This is 100% recall but slow for large tables.
7. **`azure.extensions` allowlist** must include `vector` before `CREATE EXTENSION` works on Flexible Server.
8. **text-embedding-ada-002 dimensions are fixed** at 1536. Only v3 models support reduced dimensions.
9. **pgvector 0.7+ supports halfvec** for half-precision storage, cutting storage in half with minimal quality loss.
10. **Maximum 2000 dimensions** per vector in pgvector. If your model outputs more, you must truncate.
```

### Step 2.4 — Write `03-postgresql-vector-search/02-pgvector-embeddings/practice-questions.md`

- [ ] Create `03-postgresql-vector-search/02-pgvector-embeddings/practice-questions.md`

```markdown
# Practice Questions - pgvector Embeddings

## Question 1 - Enabling pgvector

You are setting up pgvector on Azure Database for PostgreSQL Flexible Server. You run `CREATE EXTENSION vector;` and receive an error. What is the most likely cause?

- A) pgvector is not installed on Flexible Server
- B) The `vector` extension is not added to the `azure.extensions` server parameter
- C) You need to upgrade to PostgreSQL 16
- D) pgvector requires Premium tier

<details>
<summary>Answer</summary>

**B) The `vector` extension is not added to the `azure.extensions` server parameter**

On Azure Flexible Server, extensions must be allowlisted in the `azure.extensions` server parameter before they can be created. pgvector is pre-installed but not enabled by default. Run `az postgres flexible-server parameter set --name azure.extensions --value vector` first. pgvector is available on all compute tiers and PostgreSQL versions 13+.

</details>

---

## Question 2 - Distance Operators

You want to find the 10 most semantically similar documents to a query using text embeddings from Azure OpenAI. Which pgvector operator should you use?

- A) `<->` (L2 distance)
- B) `<=>` (Cosine distance)
- C) `<#>` (Inner product)
- D) `@@` (Full-text search)

<details>
<summary>Answer</summary>

**B) `<=>` (Cosine distance)**

Cosine distance is the standard metric for text embeddings because it measures the angle between vectors, making it insensitive to magnitude. Azure OpenAI embeddings are normalized, so cosine and inner product would give the same ranking, but cosine is the conventional choice for semantic text similarity. `<->` (L2) is more common for image or spatial similarity. `@@` is PostgreSQL full-text search, not vector search.

</details>

---

## Question 3 - Vector Dimensions

You store embeddings using `text-embedding-ada-002` (1536 dimensions) in a vector column. You later switch to `text-embedding-3-small` with the default 1536 dimensions. Can you search across both sets of embeddings?

- A) Yes, because both have 1536 dimensions
- B) No, because the models produce different embedding spaces even with the same dimensions
- C) Yes, but only with L2 distance
- D) No, because the column dimension must change

<details>
<summary>Answer</summary>

**B) No, because the models produce different embedding spaces even with the same dimensions**

Different embedding models map text to different vector spaces. Even though both produce 1536-dimensional vectors, the meaning of each dimension is different. Comparing embeddings from ada-002 with embeddings from text-embedding-3-small produces meaningless similarity scores. You must re-embed all existing content when switching models.

</details>

---

## Question 4 - Reduced Dimensions

Your application needs to balance search quality with storage cost. You decide to use `text-embedding-3-small` with 512 dimensions instead of the default 1536. How do you achieve this?

- A) Truncate the 1536-dimension vector to the first 512 values in PostgreSQL
- B) Set `dimensions=512` in the Azure OpenAI embedding API call
- C) Use `vector(512)` column type and pgvector automatically truncates
- D) Post-process the embedding with PCA dimensionality reduction

<details>
<summary>Answer</summary>

**B) Set `dimensions=512` in the Azure OpenAI embedding API call**

text-embedding-3-small and text-embedding-3-large support Matryoshka representation learning, which allows you to request fewer dimensions directly in the API call. The model outputs a properly normalized vector at the reduced dimension. Simple truncation (A) or PCA (D) would not preserve the Matryoshka properties. The vector column type must match the dimension of the embeddings you insert.

</details>

---

## Question 5 - Cosine vs L2

You compare the similarity search results using cosine distance (`<=>`) and L2 distance (`<->`) on the same dataset. The embeddings are NOT normalized. What do you observe?

- A) Identical result rankings for both metrics
- B) Different rankings because L2 is sensitive to vector magnitude while cosine is not
- C) Cosine always returns fewer results
- D) L2 cannot be used with non-normalized vectors

<details>
<summary>Answer</summary>

**B) Different rankings because L2 is sensitive to vector magnitude while cosine is not**

For non-normalized vectors, L2 distance considers both direction and magnitude, while cosine distance considers only direction (angle). Two vectors pointing in similar directions but with very different magnitudes would have a large L2 distance but a small cosine distance. For normalized vectors, the rankings would be equivalent.

</details>

---

## Question 6 - Batch Embedding Generation

You need to generate embeddings for 5000 documents. What is the most efficient approach with Azure OpenAI?

- A) Send all 5000 in a single API call
- B) Send one document per API call (5000 calls)
- C) Send batches of up to 2048 documents per API call (3 calls)
- D) Use the Azure OpenAI batch API with a file upload

<details>
<summary>Answer</summary>

**C) Send batches of up to 2048 documents per API call (3 calls)**

Azure OpenAI's embedding endpoint accepts up to 2048 inputs per request. Sending 5000 documents requires ceil(5000/2048) = 3 API calls. A single call with 5000 inputs would exceed the limit. One call per document would be extremely slow and waste API overhead. The batch API exists but is for offline processing with higher latency.

</details>

---

## Question 7 - Inner Product Operator

You run the following query: `SELECT id FROM items ORDER BY embedding <#> $1 LIMIT 5;`. The results have large negative values in the `<#>` column. What does this indicate?

- A) The vectors are very similar
- B) The vectors are very dissimilar
- C) The query has an error
- D) The vectors are not normalized

<details>
<summary>Answer</summary>

**A) The vectors are very similar**

pgvector's `<#>` operator returns the negative inner product. Large negative values (e.g., -0.95) indicate a high actual inner product (0.95), meaning the vectors are very similar. This inversion allows ORDER BY ASC to return the most similar results first, consistent with the other distance operators. To get the actual inner product, multiply by -1.

</details>

---

## Question 8 - halfvec Type

Your embedding table has 10 million rows with 1536-dimension vectors. Storage costs are a concern. What pgvector feature can reduce storage by approximately 50%?

- A) TOAST compression on the vector column
- B) Using the `halfvec` data type for half-precision vectors
- C) Creating an IVFFlat index to compress the vectors
- D) Setting `storage_type = compressed` on the table

<details>
<summary>Answer</summary>

**B) Using the `halfvec` data type for half-precision vectors**

pgvector 0.7+ introduces the `halfvec` type, which stores vectors in 16-bit (half-precision) floating point instead of 32-bit, cutting storage in half. For most embedding workloads, the precision loss is negligible. TOAST compression helps but does not achieve 50% reduction for random float data. Indexes do not compress the stored vectors. There is no `storage_type = compressed` option.

</details>

---

## Question 9 - Query Without Index

You have a table with 1 million embedding rows and no vector index. You run a cosine similarity search. What behavior do you observe?

- A) The query fails with an error because an index is required
- B) The query performs a sequential scan with 100% recall but slow performance
- C) pgvector automatically creates a temporary index
- D) The query returns approximate results with reduced recall

<details>
<summary>Answer</summary>

**B) The query performs a sequential scan with 100% recall but slow performance**

Without an index, pgvector computes the exact distance between the query vector and every row in the table (sequential scan). This guarantees 100% recall (all true nearest neighbors are found) but is O(n) and becomes impractical for large datasets. pgvector never auto-creates indexes. Approximate results only occur when an ANN index (IVFFlat or HNSW) is used.

</details>

---

## Question 10 - Combining Vector and SQL Filters

You need to find the 5 most similar documents to a query, but only among documents created in the last 30 days. Which query pattern is correct?

- A) `SELECT * FROM docs WHERE created_at > NOW() - INTERVAL '30 days' ORDER BY embedding <=> $1 LIMIT 5;`
- B) `SELECT * FROM docs ORDER BY embedding <=> $1 WHERE created_at > NOW() - INTERVAL '30 days' LIMIT 5;`
- C) `SELECT * FROM docs ORDER BY embedding <=> $1 LIMIT 5 HAVING created_at > NOW() - INTERVAL '30 days';`
- D) Run two separate queries and merge the results in application code

<details>
<summary>Answer</summary>

**A) `SELECT * FROM docs WHERE created_at > NOW() - INTERVAL '30 days' ORDER BY embedding <=> $1 LIMIT 5;`**

Standard SQL syntax places WHERE before ORDER BY. pgvector integrates with PostgreSQL's query planner, so the WHERE clause filters rows first (or in combination with the vector index scan), then the remaining rows are ordered by vector distance. Option B has invalid SQL syntax (WHERE after ORDER BY). Option C misuses HAVING (which applies to aggregated results). Option D is unnecessary — pgvector handles combined filtering natively.

</details>
```

### Step 2.5 — Write `03-postgresql-vector-search/02-pgvector-embeddings/hands-on-lab.md`

- [ ] Create `03-postgresql-vector-search/02-pgvector-embeddings/hands-on-lab.md`

```markdown
# Hands-On Labs - pgvector Embeddings

## Prerequisites

- Completed Lab from PostgreSQL Fundamentals (or a running Flexible Server)
- Azure OpenAI resource with a `text-embedding-3-small` deployment
- Python 3.10+ with pip
- psql client

### Initial Setup

```bash
# Reuse variables from PostgreSQL Fundamentals lab, or set them:
RESOURCE_GROUP="ai200-postgresql-lab"
SERVER_NAME="ai200pg12345"   # your server name
ADMIN_USER="pgadmin"
ADMIN_PASSWORD="your-password"
DB_NAME="vectordb"

# Install Python packages
pip install "psycopg[binary]" pgvector openai azure-identity
```

---

## Lab 1: Install pgvector and Create Vector Tables

### Objective

Enable the pgvector extension and create tables with vector columns.

### Step 1.1: Allowlist pgvector on Flexible Server

```bash
# Add vector to the extensions allowlist
az postgres flexible-server parameter set \
  --resource-group $RESOURCE_GROUP \
  --server-name $SERVER_NAME \
  --name azure.extensions \
  --value vector
```

**Expected output:**
```json
{
  "name": "azure.extensions",
  "value": "vector",
  "source": "user-override"
}
```

### Step 1.2: Create the Extension

Connect with psql and create the extension:

```bash
psql "host=$SERVER_NAME.postgres.database.azure.com \
  port=5432 dbname=$DB_NAME user=$ADMIN_USER \
  password=$ADMIN_PASSWORD sslmode=require"
```

```sql
-- Create the pgvector extension
CREATE EXTENSION IF NOT EXISTS vector;

-- Verify it is installed
SELECT extname, extversion FROM pg_extension WHERE extname = 'vector';
```

**Expected output:**
```
 extname | extversion
---------+------------
 vector  | 0.7.4
```

### Step 1.3: Create a Table with a Vector Column

```sql
-- Create documents table with embedding column
CREATE TABLE documents (
    id SERIAL PRIMARY KEY,
    title VARCHAR(255) NOT NULL,
    content TEXT NOT NULL,
    category VARCHAR(50),
    embedding vector(1536),
    created_at TIMESTAMPTZ DEFAULT NOW()
);

-- Verify the table structure
\d documents
```

**Expected output:**
```
                                       Table "public.documents"
   Column   |           Type           | Collation | Nullable |               Default
------------+--------------------------+-----------+----------+--------------------------------------
 id         | integer                  |           | not null | nextval('documents_id_seq'::regclass)
 title      | character varying(255)   |           | not null |
 content    | text                     |           | not null |
 category   | character varying(50)    |           |          |
 embedding  | vector(1536)             |           |          |
 created_at | timestamp with time zone |           |          | now()
```

Type `\q` to exit psql.

---

## Lab 2: Generate and Store Embeddings

### Objective

Generate embeddings with Azure OpenAI and store them in PostgreSQL.

### Step 2.1: Set Environment Variables

```bash
export AZURE_OPENAI_ENDPOINT="https://your-openai.openai.azure.com/"
export AZURE_OPENAI_API_KEY="your-api-key"
export PG_CONNINFO="host=$SERVER_NAME.postgres.database.azure.com port=5432 dbname=$DB_NAME user=$ADMIN_USER password=$ADMIN_PASSWORD sslmode=require"
```

### Step 2.2: Create and Run the Embedding Script

Create a file named `embed_documents.py`:

```python
import os
import psycopg
from openai import AzureOpenAI
from pgvector.psycopg import register_vector

# Azure OpenAI client
openai_client = AzureOpenAI(
    azure_endpoint=os.environ["AZURE_OPENAI_ENDPOINT"],
    api_key=os.environ["AZURE_OPENAI_API_KEY"],
    api_version="2024-02-01",
)

# Sample documents
documents = [
    ("Azure AI Search", "Azure AI Search is a cloud search service with built-in AI capabilities that enrich all types of information to help you identify and explore relevant content at scale.", "search"),
    ("PostgreSQL pgvector", "pgvector is an open-source extension for PostgreSQL that adds support for vector similarity search. It supports exact and approximate nearest neighbor search.", "database"),
    ("Azure OpenAI Service", "Azure OpenAI Service provides REST API access to OpenAI's language models including GPT-4, GPT-3.5-Turbo, and embeddings models.", "ai"),
    ("Redis Vector Search", "Redis can be used as a vector database with the RediSearch module, supporting HNSW and FLAT index types for similarity search.", "database"),
    ("Cosmos DB Vector Search", "Azure Cosmos DB supports vector search with DiskANN index, enabling efficient approximate nearest neighbor search on large-scale datasets.", "database"),
    ("Azure Machine Learning", "Azure Machine Learning is a cloud service for accelerating and managing the machine learning project lifecycle, including training and deploying models.", "ai"),
    ("PgBouncer Connection Pooling", "PgBouncer is a lightweight connection pooler for PostgreSQL that reduces the overhead of establishing new database connections.", "database"),
    ("Embedding Models", "Text embedding models convert text into dense vector representations that capture semantic meaning, enabling similarity search and clustering.", "ai"),
    ("HNSW Index Algorithm", "Hierarchical Navigable Small World graphs provide an efficient approximate nearest neighbor search algorithm with logarithmic complexity.", "algorithm"),
    ("RAG Pipeline Architecture", "Retrieval-Augmented Generation combines vector search for document retrieval with large language models for answer generation.", "architecture"),
]


def generate_embeddings(texts: list[str]) -> list[list[float]]:
    """Generate embeddings for a batch of texts."""
    response = openai_client.embeddings.create(
        input=texts, model="text-embedding-3-small"
    )
    return [item.embedding for item in response.data]


def main():
    conninfo = os.environ["PG_CONNINFO"]

    with psycopg.connect(conninfo) as conn:
        register_vector(conn)
        conn.autocommit = True

        # Generate embeddings in batch
        texts = [doc[1] for doc in documents]
        print(f"Generating embeddings for {len(texts)} documents...")
        embeddings = generate_embeddings(texts)
        print(f"Generated {len(embeddings)} embeddings, each with {len(embeddings[0])} dimensions.")

        # Insert documents with embeddings
        with conn.cursor() as cur:
            for i, (title, content, category) in enumerate(documents):
                cur.execute(
                    """INSERT INTO documents (title, content, category, embedding)
                       VALUES (%s, %s, %s, %s)""",
                    (title, content, category, embeddings[i]),
                )
            print(f"Inserted {len(documents)} documents with embeddings.")

        # Verify
        with conn.cursor() as cur:
            cur.execute("SELECT count(*), vector_dims(embedding) FROM documents GROUP BY vector_dims(embedding)")
            row = cur.fetchone()
            print(f"Total documents: {row[0]}, dimensions: {row[1]}")


if __name__ == "__main__":
    main()
```

Run the script:

```bash
python embed_documents.py
```

**Expected output:**
```
Generating embeddings for 10 documents...
Generated 10 embeddings, each with 1536 dimensions.
Inserted 10 documents with embeddings.
Total documents: 10, dimensions: 1536
```

---

## Lab 3: Similarity Search Queries

### Objective

Perform similarity searches using different distance metrics and combine with SQL filters.

### Step 3.1: Create and Run the Search Script

Create a file named `search_vectors.py`:

```python
import os
import psycopg
from openai import AzureOpenAI
from pgvector.psycopg import register_vector

openai_client = AzureOpenAI(
    azure_endpoint=os.environ["AZURE_OPENAI_ENDPOINT"],
    api_key=os.environ["AZURE_OPENAI_API_KEY"],
    api_version="2024-02-01",
)

conninfo = os.environ["PG_CONNINFO"]


def get_embedding(text: str) -> list[float]:
    response = openai_client.embeddings.create(
        input=text, model="text-embedding-3-small"
    )
    return response.data[0].embedding


def search_cosine(query: str, limit: int = 5):
    """Search using cosine distance."""
    query_emb = get_embedding(query)
    with psycopg.connect(conninfo) as conn:
        register_vector(conn)
        cur = conn.execute(
            """SELECT id, title, category, embedding <=> %s AS distance
               FROM documents ORDER BY embedding <=> %s LIMIT %s""",
            (query_emb, query_emb, limit),
        )
        return cur.fetchall()


def search_with_filter(query: str, category: str, limit: int = 5):
    """Search with category filter."""
    query_emb = get_embedding(query)
    with psycopg.connect(conninfo) as conn:
        register_vector(conn)
        cur = conn.execute(
            """SELECT id, title, category, embedding <=> %s AS distance
               FROM documents
               WHERE category = %s
               ORDER BY embedding <=> %s LIMIT %s""",
            (query_emb, category, query_emb, limit),
        )
        return cur.fetchall()


def compare_metrics(query: str):
    """Compare all three distance metrics."""
    query_emb = get_embedding(query)
    with psycopg.connect(conninfo) as conn:
        register_vector(conn)
        cur = conn.execute(
            """SELECT id, title,
                      embedding <=> %s AS cosine,
                      embedding <-> %s AS l2,
                      (embedding <#> %s) * -1 AS inner_product
               FROM documents ORDER BY embedding <=> %s LIMIT 5""",
            (query_emb, query_emb, query_emb, query_emb),
        )
        return cur.fetchall()


def main():
    # Cosine similarity search
    print("=== Cosine Search: 'vector database for AI' ===")
    results = search_cosine("vector database for AI")
    for row in results:
        print(f"  [{row[2]}] {row[1]} (distance: {row[3]:.4f})")

    # Filtered search
    print("\n=== Filtered Search: 'machine learning' in category 'ai' ===")
    results = search_with_filter("machine learning", "ai")
    for row in results:
        print(f"  [{row[2]}] {row[1]} (distance: {row[3]:.4f})")

    # Compare metrics
    print("\n=== Metric Comparison: 'similarity search algorithm' ===")
    results = compare_metrics("similarity search algorithm")
    print(f"  {'Title':<35} {'Cosine':>8} {'L2':>8} {'InnerProd':>10}")
    print(f"  {'-'*35} {'-'*8} {'-'*8} {'-'*10}")
    for row in results:
        print(f"  {row[1]:<35} {row[2]:>8.4f} {row[3]:>8.4f} {row[4]:>10.4f}")


if __name__ == "__main__":
    main()
```

Run the script:

```bash
python search_vectors.py
```

**Expected output:**
```
=== Cosine Search: 'vector database for AI' ===
  [database] Redis Vector Search (distance: 0.1523)
  [database] Cosmos DB Vector Search (distance: 0.1687)
  [database] PostgreSQL pgvector (distance: 0.1842)
  [algorithm] HNSW Index Algorithm (distance: 0.2156)
  [ai] Embedding Models (distance: 0.2298)

=== Filtered Search: 'machine learning' in category 'ai' ===
  [ai] Azure Machine Learning (distance: 0.1245)
  [ai] Azure OpenAI Service (distance: 0.2567)
  [ai] Embedding Models (distance: 0.2834)

=== Metric Comparison: 'similarity search algorithm' ===
  Title                               Cosine       L2  InnerProd
  -----------------------------------  --------  --------  ----------
  HNSW Index Algorithm                  0.1432    0.5312      0.8568
  PostgreSQL pgvector                   0.1756    0.5876      0.8244
  Redis Vector Search                   0.1923    0.6134      0.8077
  Cosmos DB Vector Search               0.2045    0.6342      0.7955
  Embedding Models                      0.2289    0.6698      0.7711
```

---

## Cleanup

If you are continuing to the Vector Search Optimization lab, keep the resources running. Otherwise:

```bash
az group delete --name $RESOURCE_GROUP --yes --no-wait
echo "Cleanup initiated."
```

---

## Lab Summary

| Lab | Key Skills Practiced |
|-----|---------------------|
| Lab 1 | pgvector installation, extension allowlisting, vector column creation |
| Lab 2 | Azure OpenAI embedding generation, batch embeddings, storing vectors with pgvector.psycopg |
| Lab 3 | Cosine/L2/inner product search, filtered vector queries, metric comparison |
```

### Step 2.6 — Create `03-postgresql-vector-search/02-pgvector-embeddings/code-examples/pgvector_embeddings.py`

- [ ] Create `03-postgresql-vector-search/02-pgvector-embeddings/code-examples/pgvector_embeddings.py`

```python
# =============================================================================
# pgvector Embeddings - Python Examples
# pip install: psycopg[binary] pgvector openai azure-identity
# =============================================================================

import os
import psycopg
from pgvector.psycopg import register_vector
from openai import AzureOpenAI


# =============================================================================
# Example 1: Setup pgvector Extension and Create Tables
# =============================================================================
def setup_pgvector(conninfo: str):
    """Create the pgvector extension and tables."""
    with psycopg.connect(conninfo) as conn:
        conn.autocommit = True
        with conn.cursor() as cur:
            # Enable pgvector
            cur.execute("CREATE EXTENSION IF NOT EXISTS vector")

            # Create a table with vector column
            cur.execute("""
                CREATE TABLE IF NOT EXISTS documents (
                    id SERIAL PRIMARY KEY,
                    title VARCHAR(255) NOT NULL,
                    content TEXT NOT NULL,
                    category VARCHAR(50),
                    embedding vector(1536),
                    created_at TIMESTAMPTZ DEFAULT NOW()
                )
            """)

            # Create a table with half-precision vectors (pgvector 0.7+)
            cur.execute("""
                CREATE TABLE IF NOT EXISTS documents_half (
                    id SERIAL PRIMARY KEY,
                    title VARCHAR(255) NOT NULL,
                    content TEXT NOT NULL,
                    embedding halfvec(1536)
                )
            """)
            print("pgvector setup complete.")


# =============================================================================
# Example 2: Generate Embeddings with Azure OpenAI
# =============================================================================
def generate_embeddings(
    texts: list[str],
    model: str = "text-embedding-3-small",
    dimensions: int | None = None,
) -> list[list[float]]:
    """Generate embeddings using Azure OpenAI."""
    client = AzureOpenAI(
        azure_endpoint=os.environ["AZURE_OPENAI_ENDPOINT"],
        api_key=os.environ["AZURE_OPENAI_API_KEY"],
        api_version="2024-02-01",
    )

    kwargs = {"input": texts, "model": model}
    if dimensions is not None:
        kwargs["dimensions"] = dimensions

    response = client.embeddings.create(**kwargs)
    return [item.embedding for item in response.data]


# =============================================================================
# Example 3: Store Embeddings with pgvector.psycopg
# =============================================================================
def store_embeddings(conninfo: str):
    """Store documents with embeddings using the pgvector Python package."""
    documents = [
        ("Azure AI Search", "Cloud search with built-in AI", "search"),
        ("PostgreSQL pgvector", "Vector similarity search extension", "database"),
        ("Azure OpenAI", "REST API access to language models", "ai"),
    ]

    # Generate embeddings in batch
    texts = [doc[1] for doc in documents]
    embeddings = generate_embeddings(texts)

    with psycopg.connect(conninfo) as conn:
        # register_vector enables passing Python lists directly as vectors
        register_vector(conn)
        conn.autocommit = True

        with conn.cursor() as cur:
            for i, (title, content, category) in enumerate(documents):
                cur.execute(
                    """INSERT INTO documents (title, content, category, embedding)
                       VALUES (%s, %s, %s, %s)""",
                    (title, content, category, embeddings[i]),
                )
            print(f"Stored {len(documents)} documents with embeddings.")


# =============================================================================
# Example 4: Similarity Search with Different Distance Metrics
# =============================================================================
def similarity_search(conninfo: str, query: str, metric: str = "cosine"):
    """Search for similar documents using the specified distance metric."""
    query_embedding = generate_embeddings([query])[0]

    operator_map = {
        "cosine": "<=>",
        "l2": "<->",
        "inner_product": "<#>",
    }
    op = operator_map[metric]

    with psycopg.connect(conninfo) as conn:
        register_vector(conn)
        cur = conn.execute(
            f"""SELECT id, title, category, embedding {op} %s AS distance
                FROM documents
                ORDER BY embedding {op} %s
                LIMIT 5""",
            (query_embedding, query_embedding),
        )
        results = cur.fetchall()
        print(f"\nSearch: '{query}' (metric: {metric})")
        for row in results:
            print(f"  [{row[2]}] {row[1]} — distance: {row[3]:.4f}")
        return results


# =============================================================================
# Example 5: Filtered Vector Search
# =============================================================================
def filtered_search(conninfo: str, query: str, category: str):
    """Combine vector search with SQL WHERE clause."""
    query_embedding = generate_embeddings([query])[0]

    with psycopg.connect(conninfo) as conn:
        register_vector(conn)
        cur = conn.execute(
            """SELECT id, title, embedding <=> %s AS distance
               FROM documents
               WHERE category = %s
               ORDER BY embedding <=> %s
               LIMIT 5""",
            (query_embedding, category, query_embedding),
        )
        results = cur.fetchall()
        print(f"\nFiltered search: '{query}' in category '{category}'")
        for row in results:
            print(f"  {row[1]} — distance: {row[2]:.4f}")
        return results


# =============================================================================
# Example 6: Distance Threshold Search
# =============================================================================
def threshold_search(conninfo: str, query: str, max_distance: float = 0.3):
    """Return only results within a distance threshold."""
    query_embedding = generate_embeddings([query])[0]

    with psycopg.connect(conninfo) as conn:
        register_vector(conn)
        cur = conn.execute(
            """SELECT id, title, embedding <=> %s AS distance
               FROM documents
               WHERE embedding <=> %s < %s
               ORDER BY embedding <=> %s""",
            (query_embedding, query_embedding, max_distance, query_embedding),
        )
        results = cur.fetchall()
        print(f"\nThreshold search: '{query}' (max distance: {max_distance})")
        if not results:
            print("  No results within threshold.")
        for row in results:
            print(f"  {row[1]} — distance: {row[2]:.4f}")
        return results


# =============================================================================
# Example 7: Reduced Dimensions (Matryoshka Embeddings)
# =============================================================================
def reduced_dimension_example(conninfo: str):
    """Demonstrate reduced-dimension embeddings."""
    text = "Vector search optimization techniques"

    # Full dimensions
    full_emb = generate_embeddings([text], dimensions=1536)[0]
    print(f"Full embedding: {len(full_emb)} dimensions")

    # Reduced dimensions
    small_emb = generate_embeddings([text], dimensions=512)[0]
    print(f"Reduced embedding: {len(small_emb)} dimensions")

    # Store in a separate table with matching dimensions
    with psycopg.connect(conninfo) as conn:
        conn.autocommit = True
        conn.execute("""
            CREATE TABLE IF NOT EXISTS documents_512 (
                id SERIAL PRIMARY KEY,
                content TEXT,
                embedding vector(512)
            )
        """)
        register_vector(conn)
        conn.execute(
            "INSERT INTO documents_512 (content, embedding) VALUES (%s, %s)",
            (text, small_emb),
        )
        print("Stored reduced-dimension embedding.")


if __name__ == "__main__":
    conninfo = os.environ.get(
        "PG_CONNINFO",
        "host=localhost port=5432 dbname=vectordb user=admin password=secret sslmode=require",
    )

    print("=== Setup ===")
    setup_pgvector(conninfo)

    print("\n=== Store Embeddings ===")
    store_embeddings(conninfo)

    print("\n=== Similarity Search ===")
    similarity_search(conninfo, "vector database for AI", metric="cosine")
    similarity_search(conninfo, "vector database for AI", metric="l2")

    print("\n=== Filtered Search ===")
    filtered_search(conninfo, "cloud search", category="search")

    print("\n=== Threshold Search ===")
    threshold_search(conninfo, "PostgreSQL extensions", max_distance=0.25)

    print("\n=== Reduced Dimensions ===")
    reduced_dimension_example(conninfo)
```

### Step 2.7 — Commit pgvector Embeddings

- [ ] Stage and commit all files in `03-postgresql-vector-search/02-pgvector-embeddings/`:

```bash
git add 03-postgresql-vector-search/02-pgvector-embeddings/
git commit -m "Add pgvector Embeddings study content (AI-200 Chunk 3)

Complete 5-file treatment covering pgvector extension setup, Azure OpenAI
embedding generation, vector storage, similarity search with cosine/L2/inner
product, and distance metric comparison."
```

---

## Task Block 3: Vector Search Optimization

### Step 3.1 — Write `03-postgresql-vector-search/03-vector-search-optimization/README.md`

- [ ] Replace the placeholder README at `03-postgresql-vector-search/03-vector-search-optimization/README.md`

```markdown
# Vector Search Optimization

## Learning Path 3: PostgreSQL Vector Search

### Overview

This module covers optimizing vector search performance in PostgreSQL using pgvector indexes, scaling strategies, RAG pipeline patterns, and hybrid search. You must understand the trade-offs between IVFFlat and HNSW indexes, how to tune index parameters, when to use hybrid search combining vector and full-text search, and how to benchmark vector search performance.

### Learning Objectives

After completing this module, you should be able to:

- Create and tune IVFFlat and HNSW indexes for vector search
- Choose the appropriate index type based on workload characteristics
- Implement hybrid search combining vector similarity with full-text search
- Design RAG (Retrieval-Augmented Generation) pipeline patterns
- Benchmark and optimize vector search performance
- Scale PostgreSQL vector workloads

### Exam Relevance

This topic falls under **"Optimize vector search solutions"** within the AI-200 data tier. Expect 2-3 questions covering:

- IVFFlat vs HNSW trade-offs (build time, query speed, recall, memory)
- Index parameter tuning (lists, probes, ef_construction, m)
- Hybrid search patterns (vector + full-text)
- RAG architecture components

### Microsoft Learn Resources

| Resource | Link |
|----------|------|
| Optimize performance using pgvector | https://learn.microsoft.com/en-us/azure/postgresql/flexible-server/how-to-optimize-performance-pgvector |
| Perform vector search with pgvector | https://learn.microsoft.com/en-us/azure/postgresql/flexible-server/how-to-use-pgvector |
| RAG with Azure Database for PostgreSQL | https://learn.microsoft.com/en-us/azure/postgresql/flexible-server/generative-ai-azure-overview |

### Study Materials in This Module

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes for vector search optimization |
| [cheat-sheet.md](cheat-sheet.md) | Index creation syntax, tuning parameters, performance tips |
| [practice-questions.md](practice-questions.md) | 10 exam-style practice questions with explanations |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step labs: create indexes, benchmark, hybrid search |
| [code-examples/](code-examples/) | Python RAG pipeline and hybrid search examples |
```

### Step 3.2 — Write `03-postgresql-vector-search/03-vector-search-optimization/notes.md`

- [ ] Create `03-postgresql-vector-search/03-vector-search-optimization/notes.md`

```markdown
# Vector Search Optimization - Study Notes

## 1. Index Types Overview

### Why Indexes Matter

Without an index, pgvector performs exact (brute-force) search by scanning every row. This guarantees 100% recall but is O(n) — impractical for tables with millions of rows. Approximate Nearest Neighbor (ANN) indexes trade a small amount of recall for dramatically faster queries.

### IVFFlat vs HNSW

| Characteristic | IVFFlat | HNSW |
|---------------|---------|------|
| **Algorithm** | Inverted File with Flat quantization | Hierarchical Navigable Small World graphs |
| **Build time** | Faster | Slower (2-3x) |
| **Query speed** | Fast | Faster (especially at high recall) |
| **Recall at default settings** | ~80-90% | ~95-99% |
| **Memory usage** | Lower | Higher (stores graph structure) |
| **Insert performance** | Fast (append to lists) | Slower (maintain graph) |
| **Requires training data** | Yes (build on populated table) | No (can build on empty table) |
| **Update cost** | Low | Moderate |
| **Best for** | Static datasets, cost-sensitive | Dynamic datasets, high-recall requirements |

**Exam tip:** HNSW is the recommended index for most production workloads because it provides higher recall out of the box and does not require pre-populated data. IVFFlat is suitable when build time and memory are constrained.

---

## 2. IVFFlat Index

### How IVFFlat Works

1. **Training phase**: Clusters the dataset into `lists` number of Voronoi cells using k-means
2. **Query phase**: Identifies the `probes` nearest cluster centers, then searches only those clusters

The trade-off is between speed (fewer probes) and recall (more probes).

### Creating an IVFFlat Index

```sql
-- Cosine distance index
CREATE INDEX idx_documents_embedding_cosine
ON documents USING ivfflat (embedding vector_cosine_ops)
WITH (lists = 100);

-- L2 distance index
CREATE INDEX idx_documents_embedding_l2
ON documents USING ivfflat (embedding vector_l2_ops)
WITH (lists = 100);

-- Inner product index
CREATE INDEX idx_documents_embedding_ip
ON documents USING ivfflat (embedding vector_ip_ops)
WITH (lists = 100);
```

### IVFFlat Parameters

| Parameter | Description | Recommendation |
|-----------|-------------|----------------|
| `lists` | Number of clusters (set at CREATE time) | sqrt(n) for < 1M rows; sqrt(n)/10 to sqrt(n) for > 1M rows |
| `probes` | Number of clusters to search (set at query time) | Start with sqrt(lists), increase for higher recall |

```sql
-- Set probes at session level
SET ivfflat.probes = 10;

-- Or per-query using a CTE/transaction
BEGIN;
SET LOCAL ivfflat.probes = 20;
SELECT * FROM documents ORDER BY embedding <=> $1 LIMIT 10;
COMMIT;
```

### IVFFlat Lists Guidelines

| Row Count | Recommended Lists |
|-----------|------------------|
| < 100K | 100 |
| 100K - 1M | sqrt(rows) ≈ 316-1000 |
| 1M - 10M | 1000-3162 |
| > 10M | sqrt(rows) |

**Exam tip:** IVFFlat requires the table to have data before building the index (the training phase clusters existing data). Building an IVFFlat index on an empty table creates an empty index that will not improve query performance.

---

## 3. HNSW Index

### How HNSW Works

1. **Build phase**: Constructs a multi-layer graph where each layer has progressively fewer nodes
2. **Query phase**: Starts at the top layer, greedily navigates to the nearest neighbors, descends to lower layers for refinement

HNSW provides logarithmic query complexity: O(log n).

### Creating an HNSW Index

```sql
-- Cosine distance index
CREATE INDEX idx_documents_embedding_hnsw
ON documents USING hnsw (embedding vector_cosine_ops)
WITH (m = 16, ef_construction = 64);

-- L2 distance index
CREATE INDEX idx_documents_embedding_hnsw_l2
ON documents USING hnsw (embedding vector_l2_ops)
WITH (m = 16, ef_construction = 64);

-- Inner product index
CREATE INDEX idx_documents_embedding_hnsw_ip
ON documents USING hnsw (embedding vector_ip_ops)
WITH (m = 16, ef_construction = 64);
```

### HNSW Parameters

| Parameter | Description | Default | Recommendation |
|-----------|-------------|---------|----------------|
| `m` | Max connections per node per layer | 16 | 16-64; higher = better recall, more memory |
| `ef_construction` | Size of dynamic candidate list during build | 64 | 64-200; higher = better recall, slower build |
| `ef_search` | Size of dynamic candidate list during query | 40 | 40-200; higher = better recall, slower query |

```sql
-- Set ef_search at session level
SET hnsw.ef_search = 100;

-- Per-query
BEGIN;
SET LOCAL hnsw.ef_search = 200;
SELECT * FROM documents ORDER BY embedding <=> $1 LIMIT 10;
COMMIT;
```

### HNSW Tuning Guidelines

| Scenario | m | ef_construction | ef_search |
|----------|---|-----------------|-----------|
| **Speed priority** | 16 | 64 | 40 |
| **Balanced** | 24 | 128 | 100 |
| **Recall priority** | 48 | 200 | 200 |
| **Maximum recall** | 64 | 256 | 400 |

**Exam tip:** HNSW can be built on an empty table (unlike IVFFlat). New rows are automatically added to the graph. This makes HNSW suitable for dynamic datasets with frequent inserts.

---

## 4. Index Operator Classes

Each distance metric requires a specific operator class:

| Metric | Operator | IVFFlat ops class | HNSW ops class |
|--------|----------|-------------------|----------------|
| L2 | `<->` | `vector_l2_ops` | `vector_l2_ops` |
| Cosine | `<=>` | `vector_cosine_ops` | `vector_cosine_ops` |
| Inner product | `<#>` | `vector_ip_ops` | `vector_ip_ops` |

**Exam tip:** The operator class in the index must match the operator used in the query. An index with `vector_cosine_ops` will NOT accelerate queries using `<->` (L2 distance). Create separate indexes if you need multiple distance metrics.

---

## 5. Scaling Strategies

### Vertical Scaling

- Move to Memory Optimized tier for vector workloads
- Increase `maintenance_work_mem` for faster index builds
- Increase `shared_buffers` for better index caching

```sql
-- Increase maintenance work memory for index building (session level)
SET maintenance_work_mem = '2GB';
CREATE INDEX ... ;  -- Index build uses up to 2GB
RESET maintenance_work_mem;
```

### Horizontal Scaling with Read Replicas

- Create read replicas for query-heavy workloads
- Replicas inherit indexes from the primary
- Route similarity search queries to replicas

```bash
# Create a read replica
az postgres flexible-server replica create \
  --resource-group myRG \
  --replica-name myserver-replica \
  --source-server myserver
```

### Partitioning

```sql
-- Partition by category for targeted vector search
CREATE TABLE documents_partitioned (
    id SERIAL,
    content TEXT,
    category VARCHAR(50),
    embedding vector(1536),
    PRIMARY KEY (id, category)
) PARTITION BY LIST (category);

CREATE TABLE documents_ai PARTITION OF documents_partitioned
    FOR VALUES IN ('ai');
CREATE TABLE documents_db PARTITION OF documents_partitioned
    FOR VALUES IN ('database');

-- Create HNSW index on each partition
CREATE INDEX ON documents_ai USING hnsw (embedding vector_cosine_ops);
CREATE INDEX ON documents_db USING hnsw (embedding vector_cosine_ops);
```

**Exam tip:** Table partitioning combined with partition pruning (WHERE category = 'ai') reduces the search space before vector similarity is computed, improving both speed and recall within the partition.

---

## 6. RAG Pipeline Patterns

### What is RAG?

Retrieval-Augmented Generation (RAG) combines vector search for document retrieval with large language models for answer generation. The pipeline:

1. **Embed the user query** using the same embedding model as the stored documents
2. **Retrieve** the top-k most similar documents from the vector store
3. **Augment** the LLM prompt with the retrieved documents as context
4. **Generate** an answer using the LLM with the augmented prompt

### RAG Architecture with PostgreSQL

```
User Query
    │
    ▼
┌──────────────┐
│ Embed Query  │  Azure OpenAI (text-embedding-3-small)
└──────┬───────┘
       │
       ▼
┌──────────────┐
│ Vector Search│  PostgreSQL + pgvector
│ (top-k docs) │  ORDER BY embedding <=> query LIMIT k
└──────┬───────┘
       │
       ▼
┌──────────────┐
│ Build Prompt │  System message + retrieved docs + user query
└──────┬───────┘
       │
       ▼
┌──────────────┐
│ LLM Generate │  Azure OpenAI (GPT-4)
└──────┬───────┘
       │
       ▼
    Answer
```

### Key RAG Parameters

| Parameter | Description | Typical Value |
|-----------|-------------|---------------|
| **k (top-k)** | Number of documents to retrieve | 3-10 |
| **Chunk size** | Size of text chunks for embedding | 500-1000 tokens |
| **Chunk overlap** | Overlap between adjacent chunks | 50-200 tokens |
| **Distance threshold** | Maximum distance for relevant results | 0.3-0.5 (cosine) |

**Exam tip:** Chunk size directly impacts retrieval quality. Too small = fragmented context. Too large = diluted relevance. 500-1000 tokens with 10-20% overlap is a common starting point.

---

## 7. Hybrid Search (Vector + Full-Text)

### Why Hybrid Search?

Vector search excels at semantic similarity but may miss exact keyword matches. Full-text search excels at keyword matching but misses semantic meaning. Hybrid search combines both for better results.

### Setting Up Full-Text Search

```sql
-- Add a tsvector column for full-text search
ALTER TABLE documents ADD COLUMN tsv tsvector
    GENERATED ALWAYS AS (to_tsvector('english', coalesce(title, '') || ' ' || coalesce(content, ''))) STORED;

-- Create a GIN index for full-text search
CREATE INDEX idx_documents_tsv ON documents USING GIN (tsv);
```

### Reciprocal Rank Fusion (RRF)

RRF is the standard method for combining results from multiple search methods:

```sql
-- Hybrid search using RRF
WITH vector_results AS (
    SELECT id, title, content,
           ROW_NUMBER() OVER (ORDER BY embedding <=> $1) AS vector_rank
    FROM documents
    ORDER BY embedding <=> $1
    LIMIT 20
),
text_results AS (
    SELECT id, title, content,
           ROW_NUMBER() OVER (ORDER BY ts_rank_cd(tsv, query) DESC) AS text_rank
    FROM documents, plainto_tsquery('english', $2) query
    WHERE tsv @@ query
    ORDER BY ts_rank_cd(tsv, query) DESC
    LIMIT 20
)
SELECT
    COALESCE(v.id, t.id) AS id,
    COALESCE(v.title, t.title) AS title,
    COALESCE(1.0 / (60 + v.vector_rank), 0) +
    COALESCE(1.0 / (60 + t.text_rank), 0) AS rrf_score
FROM vector_results v
FULL OUTER JOIN text_results t ON v.id = t.id
ORDER BY rrf_score DESC
LIMIT 10;
```

The constant 60 in RRF is the standard smoothing factor (k=60) that prevents high-ranked results from dominating excessively.

**Exam tip:** RRF is the standard hybrid search fusion method. It works by computing `1/(k + rank)` for each result from each search method and summing the scores. The constant k (usually 60) controls how much weight is given to top-ranked results.

---

## 8. Performance Benchmarking

### Key Metrics

| Metric | Description | Target |
|--------|-------------|--------|
| **Recall@k** | Fraction of true top-k results found by ANN search | > 0.95 |
| **QPS** | Queries per second | Workload-dependent |
| **Latency (p50/p99)** | Query response time | < 50ms p99 |
| **Build time** | Time to create the index | Acceptable for maintenance window |
| **Index size** | Disk space used by the index | Within storage budget |

### Measuring Recall

```sql
-- Step 1: Get exact results (no index / sequential scan)
SET enable_indexscan = off;
SET enable_bitmapscan = off;
SELECT id FROM documents ORDER BY embedding <=> $1 LIMIT 10;

-- Step 2: Get approximate results (with index)
RESET enable_indexscan;
RESET enable_bitmapscan;
SELECT id FROM documents ORDER BY embedding <=> $1 LIMIT 10;

-- Recall = intersection of both result sets / k
```

### Checking Index Usage

```sql
-- Verify the index is being used
EXPLAIN ANALYZE
SELECT id, content FROM documents
ORDER BY embedding <=> '[0.1, 0.2, ...]'
LIMIT 10;
```

**Expected output should show** `Index Scan using idx_documents_embedding_hnsw` rather than `Seq Scan`.

### Tuning for Performance

```sql
-- Increase work memory for complex queries
SET work_mem = '256MB';

-- Check current index sizes
SELECT indexname, pg_size_pretty(pg_relation_size(indexname::regclass)) AS size
FROM pg_indexes WHERE tablename = 'documents';

-- Reindex if needed (e.g., after bulk deletes)
REINDEX INDEX idx_documents_embedding_hnsw;
```
```

### Step 3.3 — Write `03-postgresql-vector-search/03-vector-search-optimization/cheat-sheet.md`

- [ ] Create `03-postgresql-vector-search/03-vector-search-optimization/cheat-sheet.md`

```markdown
# Cheat Sheet - Vector Search Optimization

## Index Creation Syntax

### IVFFlat

```sql
-- Cosine
CREATE INDEX idx_ivfflat_cosine ON items
USING ivfflat (embedding vector_cosine_ops) WITH (lists = 100);

-- L2
CREATE INDEX idx_ivfflat_l2 ON items
USING ivfflat (embedding vector_l2_ops) WITH (lists = 100);

-- Inner product
CREATE INDEX idx_ivfflat_ip ON items
USING ivfflat (embedding vector_ip_ops) WITH (lists = 100);
```

### HNSW

```sql
-- Cosine
CREATE INDEX idx_hnsw_cosine ON items
USING hnsw (embedding vector_cosine_ops) WITH (m = 16, ef_construction = 64);

-- L2
CREATE INDEX idx_hnsw_l2 ON items
USING hnsw (embedding vector_l2_ops) WITH (m = 16, ef_construction = 64);

-- Inner product
CREATE INDEX idx_hnsw_ip ON items
USING hnsw (embedding vector_ip_ops) WITH (m = 16, ef_construction = 64);
```

## Query-Time Tuning

```sql
-- IVFFlat: increase probes for better recall
SET ivfflat.probes = 10;       -- default: 1
SET ivfflat.probes = 50;       -- high recall

-- HNSW: increase ef_search for better recall
SET hnsw.ef_search = 100;      -- default: 40
SET hnsw.ef_search = 200;      -- high recall

-- Per-query tuning (does not affect other sessions)
BEGIN;
SET LOCAL hnsw.ef_search = 200;
SELECT * FROM items ORDER BY embedding <=> $1 LIMIT 10;
COMMIT;

-- Increase work memory for index build
SET maintenance_work_mem = '2GB';
CREATE INDEX ... ;
RESET maintenance_work_mem;
```

## IVFFlat lists Guidelines

| Rows | lists |
|------|-------|
| < 100K | 100 |
| 100K–1M | sqrt(rows) |
| 1M–10M | 1000–3162 |
| > 10M | sqrt(rows) |

**Probes**: start with `sqrt(lists)`, increase until recall target is met.

## HNSW Parameter Guidelines

| Scenario | m | ef_construction | ef_search |
|----------|---|-----------------|-----------|
| Speed | 16 | 64 | 40 |
| Balanced | 24 | 128 | 100 |
| Recall | 48 | 200 | 200 |
| Max recall | 64 | 256 | 400 |

## Operator Class Reference

| Distance | Operator | Ops class |
|----------|----------|-----------|
| L2 | `<->` | `vector_l2_ops` |
| Cosine | `<=>` | `vector_cosine_ops` |
| Inner product | `<#>` | `vector_ip_ops` |

**Rule**: Index ops class MUST match query operator. Mismatch = index not used.

## Hybrid Search (RRF Pattern)

```sql
-- Reciprocal Rank Fusion
WITH vector_results AS (
    SELECT id, ROW_NUMBER() OVER (ORDER BY embedding <=> $1) AS vrank
    FROM items ORDER BY embedding <=> $1 LIMIT 20
),
text_results AS (
    SELECT id, ROW_NUMBER() OVER (ORDER BY ts_rank_cd(tsv, q) DESC) AS trank
    FROM items, plainto_tsquery('english', $2) q
    WHERE tsv @@ q LIMIT 20
)
SELECT COALESCE(v.id, t.id) AS id,
       COALESCE(1.0/(60+v.vrank), 0) + COALESCE(1.0/(60+t.trank), 0) AS rrf
FROM vector_results v FULL OUTER JOIN text_results t ON v.id = t.id
ORDER BY rrf DESC LIMIT 10;
```

## Full-Text Search Setup

```sql
-- Add tsvector column
ALTER TABLE items ADD COLUMN tsv tsvector
    GENERATED ALWAYS AS (
        to_tsvector('english', coalesce(title,'') || ' ' || coalesce(content,''))
    ) STORED;

-- Create GIN index
CREATE INDEX idx_tsv ON items USING GIN (tsv);

-- Query
SELECT * FROM items WHERE tsv @@ plainto_tsquery('english', 'search terms');
```

## Performance Diagnostics

```sql
-- Check if index is used
EXPLAIN ANALYZE SELECT * FROM items ORDER BY embedding <=> $1 LIMIT 10;

-- Check index sizes
SELECT indexname, pg_size_pretty(pg_relation_size(indexname::regclass))
FROM pg_indexes WHERE tablename = 'items';

-- Disable index to measure exact search baseline
SET enable_indexscan = off;
SET enable_bitmapscan = off;
-- run query for exact results
RESET enable_indexscan;
RESET enable_bitmapscan;

-- Reindex after bulk operations
REINDEX INDEX idx_hnsw_cosine;
```

## Read Replicas

```bash
# Create a read replica
az postgres flexible-server replica create \
  --resource-group myRG \
  --replica-name myserver-replica \
  --source-server myserver

# List replicas
az postgres flexible-server replica list \
  --resource-group myRG --name myserver --output table
```

---

## IVFFlat vs HNSW Quick Decision

| Question | Answer |
|----------|--------|
| Need high recall out of the box? | HNSW |
| Building index on empty table? | HNSW (IVFFlat needs data) |
| Memory constrained? | IVFFlat |
| Frequent inserts? | HNSW (auto-adds to graph) |
| Static dataset, rebuild OK? | IVFFlat |
| Fastest query speed? | HNSW |
| Fastest build time? | IVFFlat |

---

## Common Exam Gotchas

1. **IVFFlat on empty table = useless index.** Must have data before building.
2. **HNSW can be built on empty tables.** New rows are added to the graph automatically.
3. **Ops class must match query operator.** `vector_cosine_ops` index only accelerates `<=>` queries.
4. **Default IVFFlat probes = 1.** Very low recall. Always increase for production.
5. **Default HNSW ef_search = 40.** Adequate for most cases but increase for high-recall needs.
6. **Higher m in HNSW = more memory** but better recall and faster queries.
7. **RRF constant k=60** is the standard; not configurable in pgvector (you implement it in SQL).
8. **Hybrid search is not built into pgvector.** You implement it with SQL CTEs combining vector and full-text results.
9. **Partitioning + partition pruning** can dramatically speed up filtered vector search.
10. **maintenance_work_mem** affects index build speed. Increase it before building large indexes.
```

### Step 3.4 — Write `03-postgresql-vector-search/03-vector-search-optimization/practice-questions.md`

- [ ] Create `03-postgresql-vector-search/03-vector-search-optimization/practice-questions.md`

```markdown
# Practice Questions - Vector Search Optimization

## Question 1 - Index Type Selection

You are building a document search system with 5 million embeddings. Documents are added continuously throughout the day. You need at least 95% recall. Which index type should you use?

- A) IVFFlat with high lists count
- B) HNSW with default parameters
- C) No index (sequential scan)
- D) B-tree index on the embedding column

<details>
<summary>Answer</summary>

**B) HNSW with default parameters**

HNSW provides ~95-99% recall with default settings, supports incremental inserts (new rows are automatically added to the graph), and does not require rebuilding when data changes. IVFFlat would work but needs periodic reindexing as new data arrives and provides lower default recall. Sequential scan is too slow for 5M rows. B-tree indexes do not support vector similarity search.

</details>

---

## Question 2 - IVFFlat on Empty Table

You create an IVFFlat index on a table before loading any data. After loading 1 million rows, you run a similarity search and notice it performs a sequential scan instead of using the index. What went wrong?

- A) IVFFlat does not support the distance operator you used
- B) The index was built on an empty table so it has no cluster centers
- C) You need to run VACUUM ANALYZE after loading data
- D) The table exceeds the maximum size for IVFFlat

<details>
<summary>Answer</summary>

**B) The index was built on an empty table so it has no cluster centers**

IVFFlat uses k-means clustering during index creation. If the table is empty, the clustering has no data to work with, resulting in an empty/degenerate index. You must drop and recreate the index after loading data. VACUUM ANALYZE updates statistics but does not rebuild the index. There is no maximum table size for IVFFlat.

</details>

---

## Question 3 - HNSW Parameters

You increase the `m` parameter of an HNSW index from 16 to 64. What trade-off do you accept?

- A) Faster build time, lower recall
- B) Higher memory usage, better recall and faster queries
- C) Lower memory usage, slower queries
- D) No change; m only affects the number of layers

<details>
<summary>Answer</summary>

**B) Higher memory usage, better recall and faster queries**

The `m` parameter controls the maximum number of connections per node in the graph. Higher `m` creates a denser graph with more connections, which improves recall and query speed (more paths to the target) but increases memory usage proportionally. Build time also increases because more connections must be evaluated during construction.

</details>

---

## Question 4 - Operator Class Mismatch

You create an HNSW index with `vector_cosine_ops`. You then run a query using `ORDER BY embedding <-> $1` (L2 distance). What happens?

- A) The query uses the index and returns cosine distances
- B) The query falls back to sequential scan because the operator class does not match
- C) The query fails with an error
- D) The query uses the index but returns L2 distances

<details>
<summary>Answer</summary>

**B) The query falls back to sequential scan because the operator class does not match**

The index operator class must match the query operator. An index built with `vector_cosine_ops` only accelerates `<=>` (cosine distance) queries. A query using `<->` (L2 distance) cannot use this index, so PostgreSQL falls back to a sequential scan. To use L2 distance with an index, create a separate index with `vector_l2_ops`.

</details>

---

## Question 5 - IVFFlat Probes

You have an IVFFlat index with 100 lists and the default probes setting of 1. Your recall is only about 60%. How do you improve recall without rebuilding the index?

- A) Increase `ivfflat.probes` to 10 or higher
- B) Increase `maintenance_work_mem`
- C) Run `REINDEX`
- D) Switch to L2 distance

<details>
<summary>Answer</summary>

**A) Increase `ivfflat.probes` to 10 or higher**

The `probes` parameter controls how many cluster lists are searched at query time. With probes=1 (the default), only the single nearest cluster is searched, which provides low recall. Increasing probes to sqrt(lists) = 10 for 100 lists significantly improves recall. This is a runtime setting (`SET ivfflat.probes = 10`) and does not require rebuilding the index.

</details>

---

## Question 6 - Hybrid Search

Your search system needs to find documents that match both semantic meaning and specific keywords (like product codes or technical terms). Which approach provides the best results?

- A) Use only vector search with cosine distance
- B) Use only PostgreSQL full-text search
- C) Combine vector search and full-text search using Reciprocal Rank Fusion (RRF)
- D) Use LIKE queries with vector search in a subquery

<details>
<summary>Answer</summary>

**C) Combine vector search and full-text search using Reciprocal Rank Fusion (RRF)**

Hybrid search with RRF combines the strengths of both methods: vector search captures semantic similarity (finding documents with similar meaning), while full-text search captures exact keyword matches (finding specific product codes or technical terms). RRF merges the ranked results from both methods into a single list. Pure vector search may miss exact keywords; pure full-text search misses semantic similarity.

</details>

---

## Question 7 - RAG Chunk Size

You are building a RAG pipeline. Your chunks are 50 tokens each. Users report that the AI responses lack context and give incomplete answers. What should you do?

- A) Increase the number of chunks retrieved (higher k)
- B) Increase the chunk size to 500-1000 tokens
- C) Switch from cosine to L2 distance
- D) Reduce the chunk overlap to 0

<details>
<summary>Answer</summary>

**B) Increase the chunk size to 500-1000 tokens**

Chunks of 50 tokens are too small — they contain fragments of sentences without enough context for the LLM to generate useful answers. Increasing chunk size to 500-1000 tokens provides more context per retrieved chunk. While increasing k (A) retrieves more chunks, each chunk still lacks context. The distance metric (C) and overlap (D) are not related to the problem of insufficient context.

</details>

---

## Question 8 - Index Build Performance

You need to build an HNSW index on a table with 10 million rows and 1536-dimension vectors. The build process is running out of memory. What should you do?

- A) Increase `maintenance_work_mem` to 4GB or higher
- B) Reduce the vector dimensions to 512
- C) Switch to IVFFlat which uses less memory during build
- D) Both A and C are valid approaches

<details>
<summary>Answer</summary>

**D) Both A and C are valid approaches**

Increasing `maintenance_work_mem` gives the index builder more memory to work with. Alternatively, switching to IVFFlat significantly reduces memory requirements during index build because it only stores cluster centroids in memory rather than the full graph structure. The best choice depends on whether you need HNSW's higher recall and dynamic insert capability, or if IVFFlat's lower memory footprint is acceptable.

</details>

---

## Question 9 - Partition Pruning

You partition your documents table by category and create HNSW indexes on each partition. A query filters by `WHERE category = 'database'` and orders by cosine distance. How does this improve performance?

- A) PostgreSQL searches all partitions but uses the index on each
- B) PostgreSQL prunes all partitions except 'database', then uses the HNSW index only on that partition
- C) Partitioning has no effect on vector search performance
- D) PostgreSQL merges the HNSW indexes across partitions

<details>
<summary>Answer</summary>

**B) PostgreSQL prunes all partitions except 'database', then uses the HNSW index only on that partition**

PostgreSQL's partition pruning eliminates partitions that cannot contain matching rows based on the WHERE clause. Only the 'database' partition is scanned, and the HNSW index on that partition accelerates the vector search. This is highly effective when queries consistently filter by the partition key, reducing both the search space and the index size.

</details>

---

## Question 10 - Recall Measurement

You want to measure the recall of your HNSW index. You run an exact search (sequential scan) and an approximate search (HNSW) for the same query with LIMIT 10. The exact search returns IDs {1,2,3,4,5,6,7,8,9,10} and the HNSW search returns {1,2,3,4,5,7,8,11,12,13}. What is the recall?

- A) 50%
- B) 70%
- C) 80%
- D) 100%

<details>
<summary>Answer</summary>

**B) 70%**

Recall@k = (number of true top-k results found by approximate search) / k. The true top-10 set is {1,2,3,4,5,6,7,8,9,10}. The approximate search found {1,2,3,4,5,7,8} from the true set = 7 matches. Recall = 7/10 = 70%. To improve recall, increase `hnsw.ef_search` or rebuild the index with higher `m` and `ef_construction`.

</details>
```

### Step 3.5 — Write `03-postgresql-vector-search/03-vector-search-optimization/hands-on-lab.md`

- [ ] Create `03-postgresql-vector-search/03-vector-search-optimization/hands-on-lab.md`

```markdown
# Hands-On Labs - Vector Search Optimization

## Prerequisites

- Completed pgvector Embeddings lab (documents table with embeddings)
- psql client
- Python 3.10+ with pip

### Initial Setup

```bash
# Reuse variables from previous labs
RESOURCE_GROUP="ai200-postgresql-lab"
SERVER_NAME="ai200pg12345"
ADMIN_USER="pgadmin"
ADMIN_PASSWORD="your-password"
DB_NAME="vectordb"

CONNINFO="host=$SERVER_NAME.postgres.database.azure.com port=5432 dbname=$DB_NAME user=$ADMIN_USER password=$ADMIN_PASSWORD sslmode=require"
```

---

## Lab 1: Create and Compare Indexes

### Objective

Create IVFFlat and HNSW indexes and compare their behavior.

### Step 1.1: Populate Test Data

First, ensure you have enough data. Connect with psql:

```bash
psql "$CONNINFO"
```

```sql
-- Check current row count
SELECT count(*) FROM documents;

-- If less than 1000 rows, generate synthetic data for testing
-- (In production, you would load real embeddings)
INSERT INTO documents (title, content, category, embedding)
SELECT
    'Document ' || i,
    'Content for document ' || i,
    CASE WHEN i % 3 = 0 THEN 'ai'
         WHEN i % 3 = 1 THEN 'database'
         ELSE 'architecture' END,
    -- Generate random 1536-dim vectors for testing
    (SELECT array_agg(random())::vector(1536) FROM generate_series(1, 1536))
FROM generate_series(1, 1000) AS i;

SELECT count(*) FROM documents;
```

**Expected output:**
```
 count
-------
  1010
```

### Step 1.2: Create an IVFFlat Index

```sql
-- Set higher maintenance memory for index build
SET maintenance_work_mem = '512MB';

-- Create IVFFlat index (cosine distance)
CREATE INDEX idx_ivfflat_cosine ON documents
USING ivfflat (embedding vector_cosine_ops)
WITH (lists = 32);

-- Check index size
SELECT pg_size_pretty(pg_relation_size('idx_ivfflat_cosine'));
```

**Expected output:**
```
 pg_size_pretty
----------------
 24 MB
```

### Step 1.3: Create an HNSW Index

```sql
-- Create HNSW index (cosine distance)
CREATE INDEX idx_hnsw_cosine ON documents
USING hnsw (embedding vector_cosine_ops)
WITH (m = 16, ef_construction = 64);

-- Check index size (HNSW is larger than IVFFlat)
SELECT pg_size_pretty(pg_relation_size('idx_hnsw_cosine'));
```

**Expected output:**
```
 pg_size_pretty
----------------
 48 MB
```

### Step 1.4: Compare Query Plans

```sql
-- Force use of IVFFlat index
DROP INDEX IF EXISTS idx_hnsw_cosine;
SET ivfflat.probes = 10;

EXPLAIN ANALYZE
SELECT id, title
FROM documents
ORDER BY embedding <=> (SELECT embedding FROM documents WHERE id = 1)
LIMIT 5;

-- Recreate HNSW and drop IVFFlat
CREATE INDEX idx_hnsw_cosine ON documents
USING hnsw (embedding vector_cosine_ops)
WITH (m = 16, ef_construction = 64);
DROP INDEX idx_ivfflat_cosine;

SET hnsw.ef_search = 100;

EXPLAIN ANALYZE
SELECT id, title
FROM documents
ORDER BY embedding <=> (SELECT embedding FROM documents WHERE id = 1)
LIMIT 5;
```

**Expected output (HNSW example):**
```
 Limit  (cost=... rows=5 ...)
   ->  Index Scan using idx_hnsw_cosine on documents  (cost=... rows=...)
         Order By: (embedding <=> $0)
 Planning Time: 0.xxx ms
 Execution Time: x.xxx ms
```

---

## Lab 2: Tune Index Parameters

### Objective

Observe the effect of changing HNSW ef_search on query results.

### Step 2.1: Low ef_search

```sql
-- Low ef_search (fast but lower recall)
SET hnsw.ef_search = 10;

SELECT id, title, embedding <=> (SELECT embedding FROM documents WHERE id = 1) AS distance
FROM documents
WHERE id != 1
ORDER BY embedding <=> (SELECT embedding FROM documents WHERE id = 1)
LIMIT 10;
```

### Step 2.2: High ef_search

```sql
-- High ef_search (slower but higher recall)
SET hnsw.ef_search = 200;

SELECT id, title, embedding <=> (SELECT embedding FROM documents WHERE id = 1) AS distance
FROM documents
WHERE id != 1
ORDER BY embedding <=> (SELECT embedding FROM documents WHERE id = 1)
LIMIT 10;
```

Compare the results — with higher ef_search, you may see different (better) results as more candidates are evaluated.

---

## Lab 3: Hybrid Search with Full-Text

### Objective

Combine vector similarity search with PostgreSQL full-text search using RRF.

### Step 3.1: Set Up Full-Text Search

```sql
-- Add a tsvector column
ALTER TABLE documents ADD COLUMN IF NOT EXISTS tsv tsvector
    GENERATED ALWAYS AS (
        to_tsvector('english', coalesce(title, '') || ' ' || coalesce(content, ''))
    ) STORED;

-- Create a GIN index
CREATE INDEX IF NOT EXISTS idx_documents_tsv ON documents USING GIN (tsv);

-- Test full-text search
SELECT id, title, ts_rank_cd(tsv, plainto_tsquery('english', 'vector search')) AS rank
FROM documents
WHERE tsv @@ plainto_tsquery('english', 'vector search')
ORDER BY rank DESC
LIMIT 5;
```

### Step 3.2: Run Hybrid Search with RRF

```sql
-- Hybrid search: combine vector and full-text
-- $1 = query embedding vector, $2 = text query string
WITH query_embedding AS (
    -- Use an existing document's embedding as the query for demo
    SELECT embedding FROM documents WHERE id = 1
),
vector_results AS (
    SELECT id, title,
           ROW_NUMBER() OVER (ORDER BY embedding <=> (SELECT embedding FROM query_embedding)) AS vrank
    FROM documents
    ORDER BY embedding <=> (SELECT embedding FROM query_embedding)
    LIMIT 20
),
text_results AS (
    SELECT id, title,
           ROW_NUMBER() OVER (ORDER BY ts_rank_cd(tsv, q) DESC) AS trank
    FROM documents, plainto_tsquery('english', 'vector database search') q
    WHERE tsv @@ q
    ORDER BY ts_rank_cd(tsv, q) DESC
    LIMIT 20
)
SELECT
    COALESCE(v.id, t.id) AS id,
    COALESCE(v.title, t.title) AS title,
    v.vrank,
    t.trank,
    COALESCE(1.0 / (60 + v.vrank), 0) +
    COALESCE(1.0 / (60 + t.trank), 0) AS rrf_score
FROM vector_results v
FULL OUTER JOIN text_results t ON v.id = t.id
ORDER BY rrf_score DESC
LIMIT 10;
```

**Expected output:**
```
 id  |        title        | vrank | trank |     rrf_score
-----+---------------------+-------+-------+------------------
   3 | PostgreSQL pgvector |     2 |     1 | 0.0327868852...
   4 | Redis Vector Search |     1 |     2 | 0.0327868852...
   9 | HNSW Index Algorithm|     4 |     3 | 0.0317460317...
  ...
```

Type `\q` to exit psql.

---

## Cleanup

If you are done with all PostgreSQL labs:

```bash
az group delete --name $RESOURCE_GROUP --yes --no-wait
echo "Cleanup initiated."
```

---

## Lab Summary

| Lab | Key Skills Practiced |
|-----|---------------------|
| Lab 1 | IVFFlat and HNSW index creation, size comparison, query plan analysis |
| Lab 2 | ef_search tuning, recall vs speed trade-off observation |
| Lab 3 | Full-text search setup, hybrid search with Reciprocal Rank Fusion |
```

### Step 3.6 — Create `03-postgresql-vector-search/03-vector-search-optimization/code-examples/vector_optimization.py`

- [ ] Create `03-postgresql-vector-search/03-vector-search-optimization/code-examples/vector_optimization.py`

```python
# =============================================================================
# Vector Search Optimization - Python Examples
# pip install: psycopg[binary] pgvector openai azure-identity
# =============================================================================

import os
import time
import psycopg
from pgvector.psycopg import register_vector
from openai import AzureOpenAI


# =============================================================================
# Example 1: Create and Compare Indexes
# =============================================================================
def create_indexes(conninfo: str):
    """Create IVFFlat and HNSW indexes and compare sizes."""
    with psycopg.connect(conninfo) as conn:
        conn.autocommit = True
        with conn.cursor() as cur:
            # Get row count
            cur.execute("SELECT count(*) FROM documents")
            count = cur.fetchone()[0]
            print(f"Table has {count} rows")

            # Create IVFFlat index
            lists = max(int(count ** 0.5), 10)
            print(f"\nCreating IVFFlat index (lists={lists})...")
            cur.execute("SET maintenance_work_mem = '512MB'")

            start = time.time()
            cur.execute(f"""
                CREATE INDEX IF NOT EXISTS idx_ivfflat
                ON documents USING ivfflat (embedding vector_cosine_ops)
                WITH (lists = {lists})
            """)
            ivfflat_time = time.time() - start
            print(f"IVFFlat build time: {ivfflat_time:.2f}s")

            # Create HNSW index
            print("Creating HNSW index (m=16, ef_construction=64)...")
            start = time.time()
            cur.execute("""
                CREATE INDEX IF NOT EXISTS idx_hnsw
                ON documents USING hnsw (embedding vector_cosine_ops)
                WITH (m = 16, ef_construction = 64)
            """)
            hnsw_time = time.time() - start
            print(f"HNSW build time: {hnsw_time:.2f}s")

            # Compare sizes
            cur.execute("""
                SELECT indexname,
                       pg_size_pretty(pg_relation_size(indexname::regclass)) AS size
                FROM pg_indexes
                WHERE tablename = 'documents'
                  AND indexname LIKE 'idx_%'
            """)
            print("\nIndex sizes:")
            for row in cur.fetchall():
                print(f"  {row[0]}: {row[1]}")


# =============================================================================
# Example 2: Benchmark Query Performance
# =============================================================================
def benchmark_queries(conninfo: str, num_queries: int = 50):
    """Benchmark vector search with different index settings."""
    openai_client = AzureOpenAI(
        azure_endpoint=os.environ["AZURE_OPENAI_ENDPOINT"],
        api_key=os.environ["AZURE_OPENAI_API_KEY"],
        api_version="2024-02-01",
    )

    # Generate a query embedding
    response = openai_client.embeddings.create(
        input="vector database optimization", model="text-embedding-3-small"
    )
    query_emb = response.data[0].embedding

    with psycopg.connect(conninfo) as conn:
        register_vector(conn)

        # Benchmark with different ef_search values
        for ef_search in [40, 100, 200]:
            conn.execute(f"SET hnsw.ef_search = {ef_search}")
            start = time.time()
            for _ in range(num_queries):
                conn.execute(
                    "SELECT id FROM documents ORDER BY embedding <=> %s LIMIT 10",
                    (query_emb,),
                ).fetchall()
            elapsed = time.time() - start
            qps = num_queries / elapsed
            avg_ms = (elapsed / num_queries) * 1000
            print(f"ef_search={ef_search:>3}: {qps:.1f} QPS, {avg_ms:.1f}ms avg")


# =============================================================================
# Example 3: RAG Pipeline
# =============================================================================
def rag_pipeline(conninfo: str, user_query: str):
    """Implement a basic RAG pipeline with PostgreSQL vector search."""
    openai_client = AzureOpenAI(
        azure_endpoint=os.environ["AZURE_OPENAI_ENDPOINT"],
        api_key=os.environ["AZURE_OPENAI_API_KEY"],
        api_version="2024-02-01",
    )

    # Step 1: Embed the user query
    response = openai_client.embeddings.create(
        input=user_query, model="text-embedding-3-small"
    )
    query_emb = response.data[0].embedding

    # Step 2: Retrieve top-k relevant documents
    with psycopg.connect(conninfo) as conn:
        register_vector(conn)
        conn.execute("SET hnsw.ef_search = 100")
        cur = conn.execute(
            """SELECT id, title, content, embedding <=> %s AS distance
               FROM documents
               ORDER BY embedding <=> %s
               LIMIT 5""",
            (query_emb, query_emb),
        )
        results = cur.fetchall()

    # Step 3: Build the augmented prompt
    context = "\n\n".join(
        f"[{r[1]}]: {r[2]}" for r in results
    )

    messages = [
        {
            "role": "system",
            "content": (
                "You are a helpful assistant. Answer the user's question "
                "based on the provided context. If the context does not "
                "contain enough information, say so."
            ),
        },
        {
            "role": "user",
            "content": f"Context:\n{context}\n\nQuestion: {user_query}",
        },
    ]

    # Step 4: Generate the answer
    completion = openai_client.chat.completions.create(
        model="gpt-4",
        messages=messages,
        temperature=0.3,
        max_tokens=500,
    )

    answer = completion.choices[0].message.content

    print(f"Query: {user_query}")
    print(f"\nRetrieved {len(results)} documents:")
    for r in results:
        print(f"  [{r[1]}] distance={r[3]:.4f}")
    print(f"\nAnswer: {answer}")
    return answer


# =============================================================================
# Example 4: Hybrid Search with RRF
# =============================================================================
def hybrid_search(conninfo: str, query_text: str, k: int = 10):
    """Combine vector and full-text search using Reciprocal Rank Fusion."""
    openai_client = AzureOpenAI(
        azure_endpoint=os.environ["AZURE_OPENAI_ENDPOINT"],
        api_key=os.environ["AZURE_OPENAI_API_KEY"],
        api_version="2024-02-01",
    )

    # Generate query embedding
    response = openai_client.embeddings.create(
        input=query_text, model="text-embedding-3-small"
    )
    query_emb = response.data[0].embedding

    with psycopg.connect(conninfo) as conn:
        register_vector(conn)
        cur = conn.execute(
            """
            WITH vector_results AS (
                SELECT id, title,
                       ROW_NUMBER() OVER (ORDER BY embedding <=> %s) AS vrank
                FROM documents
                ORDER BY embedding <=> %s
                LIMIT 20
            ),
            text_results AS (
                SELECT id, title,
                       ROW_NUMBER() OVER (
                           ORDER BY ts_rank_cd(tsv, plainto_tsquery('english', %s)) DESC
                       ) AS trank
                FROM documents
                WHERE tsv @@ plainto_tsquery('english', %s)
                LIMIT 20
            )
            SELECT
                COALESCE(v.id, t.id) AS id,
                COALESCE(v.title, t.title) AS title,
                v.vrank,
                t.trank,
                COALESCE(1.0 / (60 + v.vrank), 0) +
                COALESCE(1.0 / (60 + t.trank), 0) AS rrf_score
            FROM vector_results v
            FULL OUTER JOIN text_results t ON v.id = t.id
            ORDER BY rrf_score DESC
            LIMIT %s
            """,
            (query_emb, query_emb, query_text, query_text, k),
        )
        results = cur.fetchall()

    print(f"Hybrid search: '{query_text}'")
    print(f"{'ID':>4} {'Title':<30} {'VRank':>6} {'TRank':>6} {'RRF':>8}")
    print(f"{'-'*4} {'-'*30} {'-'*6} {'-'*6} {'-'*8}")
    for r in results:
        vrank = str(r[2]) if r[2] else "-"
        trank = str(r[3]) if r[3] else "-"
        print(f"{r[0]:>4} {r[1]:<30} {vrank:>6} {trank:>6} {r[4]:>8.5f}")

    return results


# =============================================================================
# Example 5: Measure Recall
# =============================================================================
def measure_recall(conninfo: str, k: int = 10):
    """Compare exact vs approximate search to measure recall."""
    openai_client = AzureOpenAI(
        azure_endpoint=os.environ["AZURE_OPENAI_ENDPOINT"],
        api_key=os.environ["AZURE_OPENAI_API_KEY"],
        api_version="2024-02-01",
    )

    response = openai_client.embeddings.create(
        input="vector similarity search", model="text-embedding-3-small"
    )
    query_emb = response.data[0].embedding

    with psycopg.connect(conninfo) as conn:
        register_vector(conn)

        # Exact search (disable indexes)
        conn.execute("SET enable_indexscan = off")
        conn.execute("SET enable_bitmapscan = off")
        cur = conn.execute(
            "SELECT id FROM documents ORDER BY embedding <=> %s LIMIT %s",
            (query_emb, k),
        )
        exact_ids = set(row[0] for row in cur.fetchall())

        # Approximate search (with index)
        conn.execute("RESET enable_indexscan")
        conn.execute("RESET enable_bitmapscan")
        cur = conn.execute(
            "SELECT id FROM documents ORDER BY embedding <=> %s LIMIT %s",
            (query_emb, k),
        )
        approx_ids = set(row[0] for row in cur.fetchall())

    recall = len(exact_ids & approx_ids) / k
    print(f"Exact top-{k}:  {sorted(exact_ids)}")
    print(f"Approx top-{k}: {sorted(approx_ids)}")
    print(f"Recall@{k}: {recall:.0%}")
    return recall


if __name__ == "__main__":
    conninfo = os.environ.get("PG_CONNINFO", "host=localhost dbname=vectordb ...")

    print("=== Index Comparison ===")
    create_indexes(conninfo)

    # Uncomment to run (requires Azure OpenAI credentials):
    # print("\n=== Benchmark ===")
    # benchmark_queries(conninfo)

    # print("\n=== RAG Pipeline ===")
    # rag_pipeline(conninfo, "How does pgvector perform similarity search?")

    # print("\n=== Hybrid Search ===")
    # hybrid_search(conninfo, "vector database search")

    # print("\n=== Recall Measurement ===")
    # measure_recall(conninfo)
```

### Step 3.7 — Commit Vector Search Optimization

- [ ] Stage and commit all files in `03-postgresql-vector-search/03-vector-search-optimization/`:

```bash
git add 03-postgresql-vector-search/03-vector-search-optimization/
git commit -m "Add Vector Search Optimization study content (AI-200 Chunk 3)

Complete 5-file treatment covering IVFFlat vs HNSW indexes, index tuning
parameters, hybrid search with RRF, RAG pipeline patterns, and performance
benchmarking."
```

---

## Task Block 4: Redis Data Operations (C#)

### Step 4.1 — Write `04-azure-managed-redis/01-redis-data-operations/README.md`

- [ ] Replace the placeholder README at `04-azure-managed-redis/01-redis-data-operations/README.md`

```markdown
# Redis Data Operations

## Learning Path 4: Azure Managed Redis

### Overview

This module covers Azure Managed Redis — the fully managed Redis service for caching, session management, and data operations. You must understand the available tiers, caching strategies (cache-aside, write-through, write-behind), Redis data types, TTL management, and how to use StackExchange.Redis for C# applications.

### Learning Objectives

After completing this module, you should be able to:

- Choose the appropriate Azure Managed Redis tier for a workload
- Implement cache-aside, write-through, and write-behind caching patterns
- Work with Redis data types: strings, hashes, lists, sets, sorted sets
- Configure TTL policies and eviction strategies
- Use StackExchange.Redis for connection management and data operations
- Monitor Redis performance and memory usage

### Exam Relevance

This topic falls under **"Implement caching and data solutions"** within the AI-200 data tier. Expect 3-4 questions covering:

- Redis tier selection and sizing
- Caching pattern selection for given scenarios
- Data type selection for specific use cases
- TTL and eviction policy configuration
- StackExchange.Redis connection patterns

### Microsoft Learn Resources

| Resource | Link |
|----------|------|
| Azure Managed Redis overview | https://learn.microsoft.com/en-us/azure/azure-cache-for-redis/managed-redis-overview |
| Best practices for Azure Cache for Redis | https://learn.microsoft.com/en-us/azure/azure-cache-for-redis/cache-best-practices |
| Caching guidance | https://learn.microsoft.com/en-us/azure/architecture/best-practices/caching |

### Study Materials in This Module

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes for Redis data operations |
| [cheat-sheet.md](cheat-sheet.md) | CLI commands, data type syntax, connection patterns |
| [practice-questions.md](practice-questions.md) | 10 exam-style practice questions with explanations |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step labs: provision, connect, cache patterns |
| [code-examples/](code-examples/) | C# StackExchange.Redis examples |
```

### Step 4.2 — Write `04-azure-managed-redis/01-redis-data-operations/notes.md`

- [ ] Create `04-azure-managed-redis/01-redis-data-operations/notes.md`

```markdown
# Redis Data Operations - Study Notes

## 1. Azure Managed Redis Overview

### What is Azure Managed Redis?

Azure Managed Redis is a fully managed, in-memory data store based on Redis. It provides sub-millisecond latency for caching, session management, real-time analytics, and message brokering. Azure manages patching, scaling, replication, and failover.

### Azure Managed Redis Tiers

| Tier | Description | Use Case |
|------|-------------|----------|
| **Memory Optimized** | High memory-to-compute ratio, Redis on Flash | Large datasets, cost-effective caching |
| **Balanced** | Equal compute and memory | General-purpose production workloads |
| **Compute Optimized** | High compute-to-memory ratio | CPU-intensive operations, Lua scripting |
| **Flash Optimized** | NVMe flash-backed, very large datasets | Datasets exceeding RAM, cost-sensitive |

### Azure Cache for Redis Tiers (Classic)

| Tier | Description | SLA | Replication | Max Size |
|------|-------------|-----|-------------|----------|
| **Basic** | Single node, no SLA | None | No | 53 GB |
| **Standard** | Two-node replicated | 99.9% | Primary/replica | 53 GB |
| **Premium** | Enterprise features | 99.9% | Primary/replica + clustering | 120 GB per shard |
| **Enterprise** | Redis Enterprise, RediSearch, RedisJSON | 99.99% | Active geo-replication | 2 TB |
| **Enterprise Flash** | NVMe flash storage | 99.99% | Active geo-replication | 4.5 TB |

**Exam tip:** Basic tier has no SLA and no replication — use only for dev/test. For production, use Standard (minimum) or Premium. Enterprise tiers add RediSearch (vector search) and RedisJSON modules. Vector search requires Enterprise or Enterprise Flash tier.

### Key Features by Tier

| Feature | Basic | Standard | Premium | Enterprise |
|---------|-------|----------|---------|------------|
| SLA | None | 99.9% | 99.9% | 99.99% |
| Replication | No | Yes | Yes | Yes |
| Clustering | No | No | Yes | Yes |
| Persistence (RDB/AOF) | No | No | Yes | Yes |
| VNet injection | No | No | Yes | Yes |
| Geo-replication | No | No | Passive | Active |
| Zone redundancy | No | No | Yes | Yes |
| RediSearch module | No | No | No | Yes |
| RedisJSON module | No | No | No | Yes |

---

## 2. Caching Strategies

### Cache-Aside (Lazy Loading)

The application manages the cache explicitly. On a cache miss, the application fetches from the database and populates the cache.

```
1. App checks cache for data
2. Cache miss → App reads from database
3. App writes data to cache (with TTL)
4. Return data to caller
```

**Pros:** Only requested data is cached; cache failures do not block reads.
**Cons:** Cache miss penalty (extra round trip); data can become stale.

```csharp
public async Task<Product?> GetProductAsync(string productId)
{
    // 1. Try cache first
    string cacheKey = $"product:{productId}";
    string? cached = await _cache.StringGetAsync(cacheKey);

    if (cached != null)
        return JsonSerializer.Deserialize<Product>(cached);

    // 2. Cache miss — read from database
    Product? product = await _dbContext.Products.FindAsync(productId);

    if (product != null)
    {
        // 3. Populate cache with TTL
        await _cache.StringSetAsync(
            cacheKey,
            JsonSerializer.Serialize(product),
            TimeSpan.FromMinutes(30)
        );
    }

    return product;
}
```

### Write-Through

Every write goes to both the cache and the database synchronously. The cache is always up to date.

```
1. App writes data to cache AND database (in same operation)
2. Cache is always consistent with database
3. Reads always hit the cache (no misses after first write)
```

**Pros:** Cache is always current; reads are fast.
**Cons:** Write latency is higher (two writes); unused data may fill the cache.

```csharp
public async Task UpdateProductAsync(Product product)
{
    // Write to database
    _dbContext.Products.Update(product);
    await _dbContext.SaveChangesAsync();

    // Write to cache (synchronous with DB write)
    string cacheKey = $"product:{product.Id}";
    await _cache.StringSetAsync(
        cacheKey,
        JsonSerializer.Serialize(product),
        TimeSpan.FromMinutes(30)
    );
}
```

### Write-Behind (Write-Back)

Writes go to the cache first, then asynchronously to the database. Improves write performance at the cost of potential data loss.

```
1. App writes data to cache
2. Cache acknowledges write immediately
3. Background process writes to database asynchronously
```

**Pros:** Very fast writes; reduces database load.
**Cons:** Risk of data loss if cache fails before DB write; eventual consistency.

**Exam tip:** Cache-aside is the most commonly tested pattern and the default choice for most scenarios. Write-through is used when cache consistency is critical. Write-behind is used when write performance matters more than durability.

### Cache Strategy Decision Matrix

| Requirement | Strategy |
|-------------|----------|
| Minimize cache memory usage | Cache-aside (only caches requested data) |
| Always-fresh cache data | Write-through |
| Maximum write performance | Write-behind |
| Tolerant of stale data | Cache-aside with TTL |
| Cannot tolerate stale data | Write-through |
| Database-heavy write workload | Write-behind |

---

## 3. Redis Data Types

### Strings

The most basic Redis type. Can store text, numbers, or serialized objects (up to 512 MB).

```bash
# redis-cli
SET user:1:name "Alice"
GET user:1:name           # "Alice"
SET counter 0
INCR counter              # 1
INCRBY counter 10         # 11
SET session:abc "data" EX 3600  # Set with 1-hour TTL
```

**Use cases:** Caching serialized objects, counters, session tokens, feature flags.

### Hashes

Maps of field-value pairs. Ideal for representing objects without serialization.

```bash
HSET user:1 name "Alice" email "alice@example.com" age "30"
HGET user:1 name          # "Alice"
HGETALL user:1            # name "Alice" email "alice@example.com" age "30"
HINCRBY user:1 age 1      # 31
HDEL user:1 age
HEXISTS user:1 name       # 1 (true)
```

**Use cases:** User profiles, product details, configuration objects (partial updates without full deserialization).

### Lists

Ordered collections of strings. Supports push/pop from both ends (deque behavior).

```bash
LPUSH queue:tasks "task3" "task2" "task1"
RPOP queue:tasks          # "task3"
LRANGE queue:tasks 0 -1   # All elements
LLEN queue:tasks           # Length
LTRIM queue:tasks 0 99    # Keep only first 100 elements
```

**Use cases:** Task queues, recent activity feeds, message buffers.

### Sets

Unordered collections of unique strings. Supports set operations (union, intersection, difference).

```bash
SADD tags:doc1 "azure" "redis" "cache"
SADD tags:doc2 "azure" "postgresql" "vector"
SMEMBERS tags:doc1             # {"azure", "redis", "cache"}
SINTER tags:doc1 tags:doc2     # {"azure"}
SUNION tags:doc1 tags:doc2     # {"azure", "redis", "cache", "postgresql", "vector"}
SISMEMBER tags:doc1 "redis"    # 1 (true)
SCARD tags:doc1                # 3 (cardinality)
```

**Use cases:** Tags, unique visitors, permissions, social relationships.

### Sorted Sets

Like sets, but each member has a score. Members are ordered by score.

```bash
ZADD leaderboard 100 "Alice" 200 "Bob" 150 "Charlie"
ZRANGE leaderboard 0 -1 WITHSCORES        # Ascending by score
ZREVRANGE leaderboard 0 2 WITHSCORES      # Top 3 descending
ZRANK leaderboard "Alice"                  # 0 (rank by score ascending)
ZSCORE leaderboard "Bob"                   # "200"
ZINCRBY leaderboard 50 "Alice"             # 150
ZRANGEBYSCORE leaderboard 100 200          # Members with score 100-200
```

**Use cases:** Leaderboards, priority queues, time-series data (score = timestamp), rate limiting.

### Data Type Selection Guide

| Scenario | Data Type | Reason |
|----------|-----------|--------|
| Cache a serialized object | String | Simple key-value; JSON serialized |
| Store user profile fields | Hash | Individual field access without deserialization |
| Task queue (FIFO) | List | LPUSH + RPOP for queue behavior |
| Track unique visitors | Set | Automatic deduplication |
| Leaderboard with scores | Sorted Set | Ordered by score, efficient ranking |
| Rate limiting (sliding window) | Sorted Set | Score = timestamp; ZRANGEBYSCORE for window |
| Session data | String or Hash | String for simple tokens; Hash for structured session data |
| Feature flags | String | SET/GET with simple boolean or JSON |

---

## 4. TTL Management

### Setting TTL

```bash
# Set TTL at creation
SET key "value" EX 3600       # Expires in 3600 seconds
SET key "value" PX 60000      # Expires in 60000 milliseconds
SET key "value" EXAT 1700000  # Expires at Unix timestamp (seconds)
SET key "value" PXAT 17000000 # Expires at Unix timestamp (milliseconds)

# Set TTL on existing key
EXPIRE key 3600               # Seconds
PEXPIRE key 60000             # Milliseconds

# Check remaining TTL
TTL key                       # Seconds (-1 = no TTL, -2 = key does not exist)
PTTL key                      # Milliseconds

# Remove TTL (make key persistent)
PERSIST key
```

### Eviction Policies

When Redis reaches its memory limit (`maxmemory`), the eviction policy determines which keys are removed:

| Policy | Description | Use Case |
|--------|-------------|----------|
| `noeviction` | Return error on writes when full | Data must not be lost |
| `allkeys-lru` | Evict least recently used key | General-purpose caching |
| `allkeys-lfu` | Evict least frequently used key | Frequency-based caching |
| `volatile-lru` | Evict LRU among keys with TTL | Mix of cache and persistent keys |
| `volatile-lfu` | Evict LFU among keys with TTL | Mix of cache and persistent keys |
| `allkeys-random` | Evict random key | When all keys are equally important |
| `volatile-random` | Evict random key with TTL | Random eviction of expiring keys |
| `volatile-ttl` | Evict key with shortest TTL | Prioritize longer-lived data |

**Exam tip:** `allkeys-lru` is the most common eviction policy for caching workloads. `noeviction` is used when data loss is unacceptable (but writes will fail when memory is full). `volatile-*` policies only evict keys that have a TTL set.

---

## 5. StackExchange.Redis Connection Management

### ConnectionMultiplexer

The `ConnectionMultiplexer` is the central object in StackExchange.Redis. It manages connections to Redis and should be created once and reused throughout the application lifetime.

```csharp
using StackExchange.Redis;

// Create once and reuse (singleton pattern)
ConnectionMultiplexer redis = ConnectionMultiplexer.Connect(
    "myredis.redis.cache.windows.net:6380,password=accesskey,ssl=True,abortConnect=False"
);

// Get an IDatabase instance (lightweight, no connection overhead)
IDatabase db = redis.GetDatabase();

// Get a subscriber for pub/sub
ISubscriber sub = redis.GetSubscriber();

// Get server for admin commands
IServer server = redis.GetServer("myredis.redis.cache.windows.net:6380");
```

### Connection String Parameters

| Parameter | Description | Default |
|-----------|-------------|---------|
| `ssl` | Enable TLS encryption | false |
| `abortConnect` | Fail immediately if cannot connect | true (set to false for resilience) |
| `connectTimeout` | Connection timeout in ms | 5000 |
| `syncTimeout` | Synchronous operation timeout in ms | 5000 |
| `asyncTimeout` | Async operation timeout in ms | 5000 |
| `connectRetry` | Number of connection retries | 3 |
| `password` | Authentication password (access key) | none |

**Exam tip:** Always set `abortConnect=False` in production. This allows the application to start even if Redis is temporarily unavailable, reconnecting automatically when Redis becomes available. The default `True` throws an exception if the initial connection fails.

### Best Practices

1. **Use a singleton ConnectionMultiplexer** — creating multiple multiplexers wastes connections
2. **Set `abortConnect=False`** — allows graceful degradation
3. **Use async methods** (`StringGetAsync`, `StringSetAsync`) for non-blocking operations
4. **Handle `RedisConnectionException`** for transient failures
5. **Use `IDatabase` from `GetDatabase()`** — it is lightweight and thread-safe
6. **Register for connection events** for monitoring:

```csharp
redis.ConnectionFailed += (sender, args) =>
    Console.WriteLine($"Connection failed: {args.Exception}");

redis.ConnectionRestored += (sender, args) =>
    Console.WriteLine("Connection restored");
```
```

### Step 4.3 — Write `04-azure-managed-redis/01-redis-data-operations/cheat-sheet.md`

- [ ] Create `04-azure-managed-redis/01-redis-data-operations/cheat-sheet.md`

```markdown
# Cheat Sheet - Redis Data Operations

## Azure CLI — Redis Management

```bash
# Create Azure Cache for Redis (Standard tier)
az redis create --resource-group myRG --name myredis \
  --location eastus --sku Standard --vm-size c1

# Create Azure Managed Redis
az redisenterprise create --resource-group myRG --name myredis \
  --location eastus --sku Balanced_B5

# Show connection details
az redis show --resource-group myRG --name myredis \
  --query "{Host:hostName, Port:sslPort, Key:accessKeys.primaryKey}"

# List access keys
az redis list-keys --resource-group myRG --name myredis

# Regenerate access key
az redis regenerate-keys --resource-group myRG --name myredis --key-type Primary

# Update Redis settings
az redis update --resource-group myRG --name myredis \
  --set redisConfiguration.maxmemory-policy=allkeys-lru

# Delete Redis
az redis delete --resource-group myRG --name myredis --yes
```

## redis-cli Connection

```bash
# Connect with TLS (Azure default port 6380)
redis-cli -h myredis.redis.cache.windows.net -p 6380 -a "accesskey" --tls

# Ping to test connection
PING    # PONG

# Get server info
INFO server
INFO memory
INFO clients
```

## Data Type Commands

### Strings

```bash
SET key "value"                    # Set a string
SET key "value" EX 3600            # Set with 1-hour TTL
GET key                            # Get value
DEL key                            # Delete key
INCR counter                       # Increment by 1
INCRBY counter 10                  # Increment by 10
MSET k1 "v1" k2 "v2" k3 "v3"     # Set multiple
MGET k1 k2 k3                     # Get multiple
SETNX key "value"                  # Set only if not exists
SETEX key 3600 "value"             # Set with TTL (atomic)
```

### Hashes

```bash
HSET user:1 name "Alice" age "30"  # Set fields
HGET user:1 name                   # Get one field
HGETALL user:1                     # Get all fields
HMGET user:1 name age              # Get multiple fields
HDEL user:1 age                    # Delete a field
HINCRBY user:1 age 1               # Increment numeric field
HEXISTS user:1 name                # Check field exists
HLEN user:1                        # Number of fields
```

### Lists

```bash
LPUSH queue "c" "b" "a"           # Push left: [a, b, c]
RPUSH queue "d"                    # Push right: [a, b, c, d]
RPOP queue                         # Pop right: "d"
LPOP queue                         # Pop left: "a"
LRANGE queue 0 -1                  # Get all elements
LLEN queue                         # Length
LINDEX queue 0                     # Element at index
LTRIM queue 0 99                   # Keep first 100
```

### Sets

```bash
SADD tags "azure" "redis" "cache"  # Add members
SMEMBERS tags                      # All members
SISMEMBER tags "redis"             # Check membership (1/0)
SCARD tags                         # Cardinality
SREM tags "cache"                  # Remove member
SINTER set1 set2                   # Intersection
SUNION set1 set2                   # Union
SDIFF set1 set2                    # Difference
```

### Sorted Sets

```bash
ZADD board 100 "Alice" 200 "Bob"   # Add with scores
ZRANGE board 0 -1 WITHSCORES       # All, ascending
ZREVRANGE board 0 2 WITHSCORES     # Top 3, descending
ZSCORE board "Alice"                # Get score
ZRANK board "Alice"                 # Rank (0-based, ascending)
ZINCRBY board 50 "Alice"            # Increment score
ZRANGEBYSCORE board 100 200         # By score range
ZREM board "Alice"                  # Remove member
ZCARD board                         # Cardinality
```

## TTL Commands

```bash
SET key "val" EX 3600     # Set with TTL (seconds)
EXPIRE key 3600           # Add TTL to existing key
PEXPIRE key 60000         # TTL in milliseconds
TTL key                   # Remaining TTL (-1=none, -2=missing)
PERSIST key               # Remove TTL
```

## C# StackExchange.Redis Snippets

```csharp
// NuGet: StackExchange.Redis

// Connection (singleton)
var redis = ConnectionMultiplexer.Connect(
    "myredis.redis.cache.windows.net:6380,password=key,ssl=True,abortConnect=False"
);
IDatabase db = redis.GetDatabase();

// String operations
await db.StringSetAsync("key", "value", TimeSpan.FromMinutes(30));
string? val = await db.StringGetAsync("key");
long counter = await db.StringIncrementAsync("counter");

// Hash operations
await db.HashSetAsync("user:1", new HashEntry[] {
    new("name", "Alice"), new("email", "alice@example.com")
});
string? name = await db.HashGetAsync("user:1", "name");
HashEntry[] all = await db.HashGetAllAsync("user:1");

// List operations
await db.ListLeftPushAsync("queue", "task1");
string? task = await db.ListRightPopAsync("queue");
long length = await db.ListLengthAsync("queue");

// Set operations
await db.SetAddAsync("tags", "azure");
bool isMember = await db.SetContainsAsync("tags", "azure");
RedisValue[] members = await db.SetMembersAsync("tags");

// Sorted set operations
await db.SortedSetAddAsync("board", "Alice", 100);
SortedSetEntry[]? top = await db.SortedSetRangeByRankWithScoresAsync("board", 0, 9, Order.Descending);

// TTL
await db.KeyExpireAsync("key", TimeSpan.FromHours(1));
TimeSpan? ttl = await db.KeyTimeToLiveAsync("key");

// Delete
await db.KeyDeleteAsync("key");
```

---

## Important Defaults

### Azure Cache for Redis Defaults

| Setting | Default |
|---------|---------|
| SSL port | 6380 |
| Non-SSL port | 6379 (disabled by default) |
| Eviction policy | `volatile-lru` |
| Max memory policy | Depends on tier |
| Persistence | Disabled (Premium: optional RDB/AOF) |
| Minimum TLS | 1.2 |
| Clustering | Disabled (Premium: optional) |

### StackExchange.Redis Defaults

| Setting | Default |
|---------|---------|
| ssl | false |
| abortConnect | true |
| connectTimeout | 5000 ms |
| syncTimeout | 5000 ms |
| asyncTimeout | 5000 ms |
| connectRetry | 3 |
| keepAlive | 60 seconds |
| database | 0 |

---

## Caching Pattern Quick Reference

| Pattern | When to Use | Trade-off |
|---------|-------------|-----------|
| Cache-aside | Most scenarios | Stale data possible; cache miss penalty |
| Write-through | Consistency critical | Higher write latency |
| Write-behind | Write-heavy workloads | Risk of data loss |

---

## Common Exam Gotchas

1. **Basic tier has no SLA and no replication.** Dev/test only.
2. **Default eviction is `volatile-lru`** — only evicts keys WITH a TTL. Use `allkeys-lru` for general caching.
3. **`abortConnect` defaults to true** in StackExchange.Redis. Set to `false` for production.
4. **ConnectionMultiplexer is a singleton** — creating multiple instances wastes connections and memory.
5. **SSL port is 6380**, not 6379. Non-SSL is disabled by default on Azure.
6. **Enterprise tier required for RediSearch** (vector search) and RedisJSON modules.
7. **Hashes save memory** vs serialized JSON strings for objects with many fields.
8. **SETNX is atomic** — use it for distributed locks, not GET-then-SET.
9. **Sorted sets are ordered by score** — use for leaderboards, not alphabetical ordering.
10. **`volatile-*` eviction policies only evict keys with TTL.** Keys without TTL are never evicted.
```

### Step 4.4 — Write `04-azure-managed-redis/01-redis-data-operations/practice-questions.md`

- [ ] Create `04-azure-managed-redis/01-redis-data-operations/practice-questions.md`

```markdown
# Practice Questions - Redis Data Operations

## Question 1 - Tier Selection

Your production application requires high availability with an SLA, data persistence, and clustering for horizontal scaling. Which Azure Cache for Redis tier should you use?

- A) Basic
- B) Standard
- C) Premium
- D) Enterprise

<details>
<summary>Answer</summary>

**C) Premium**

Premium tier provides an SLA (99.9%), data persistence (RDB/AOF), and clustering for horizontal scaling. Basic has no SLA or replication. Standard has replication and SLA but no clustering or persistence. Enterprise provides these features plus modules like RediSearch, but is more expensive than needed if you do not require those modules.

</details>

---

## Question 2 - Caching Strategy

Your application reads user profiles frequently but updates them rarely. You want to minimize cache memory usage by only caching profiles that are actually requested. Which caching strategy should you use?

- A) Write-through
- B) Write-behind
- C) Cache-aside
- D) Read-through with pre-warming

<details>
<summary>Answer</summary>

**C) Cache-aside**

Cache-aside (lazy loading) only caches data when it is first requested. This minimizes memory usage because unrequested profiles are never cached. Write-through would cache every profile on write, including those never read. Write-behind has the same issue plus added complexity. Pre-warming loads data proactively, which contradicts the goal of minimizing cache memory.

</details>

---

## Question 3 - Data Type Selection

You need to implement a real-time leaderboard that displays the top 100 players ranked by score. Players' scores change frequently. Which Redis data type is most appropriate?

- A) String (serialized JSON array)
- B) Hash
- C) List
- D) Sorted Set

<details>
<summary>Answer</summary>

**D) Sorted Set**

Sorted sets store members with associated scores and maintain automatic ordering. `ZREVRANGE board 0 99 WITHSCORES` retrieves the top 100 players in O(log(N) + M) time. `ZINCRBY` updates scores atomically. A JSON string would require deserializing, sorting, and re-serializing on every update. Hashes do not maintain ordering. Lists are ordered by insertion, not by score.

</details>

---

## Question 4 - Eviction Policy

Your Redis cache stores both cached data (with TTL) and application state (without TTL). When memory is full, you want to evict only the cached data, not the application state. Which eviction policy should you use?

- A) `allkeys-lru`
- B) `volatile-lru`
- C) `noeviction`
- D) `allkeys-random`

<details>
<summary>Answer</summary>

**B) `volatile-lru`**

`volatile-lru` only evicts keys that have a TTL set, using the Least Recently Used algorithm. Keys without TTL (application state) are never evicted. `allkeys-lru` would evict any key regardless of TTL. `noeviction` would return errors when memory is full. `allkeys-random` randomly evicts any key.

</details>

---

## Question 5 - Connection Pattern

A developer creates a new `ConnectionMultiplexer` for each HTTP request in their ASP.NET application. Users report intermittent connection timeouts and high Redis connection counts. What is the root cause?

- A) The Redis tier is too small
- B) Creating a new ConnectionMultiplexer per request exhausts connections
- C) The syncTimeout is too low
- D) SSL is causing connection overhead

<details>
<summary>Answer</summary>

**B) Creating a new ConnectionMultiplexer per request exhausts connections**

`ConnectionMultiplexer` should be a singleton — it manages a pool of connections and is designed to be shared across the application. Creating one per request opens many connections, exhausts the Redis connection limit, and adds unnecessary overhead. The fix is to register it as a singleton in the DI container or use a static instance.

</details>

---

## Question 6 - Hash vs String

You need to cache user profiles containing 15 fields. Your application frequently reads and updates individual fields (e.g., updating only the user's last login time). Which approach is more efficient?

- A) Store the entire profile as a JSON string with SET/GET
- B) Store each field as a separate string key
- C) Use a Redis hash with HSET/HGET
- D) Use a Redis list with field-value pairs

<details>
<summary>Answer</summary>

**C) Use a Redis hash with HSET/HGET**

Redis hashes allow reading and writing individual fields without deserializing the entire object. Updating the last login time with `HSET user:1 lastLogin "2024-01-15"` is more efficient than GET-deserialize-modify-serialize-SET for a JSON string. Separate string keys waste memory on per-key overhead. Lists are not suited for named field access.

</details>

---

## Question 7 - TTL Behavior

You set a key with `SET user:session "data" EX 1800` (30-minute TTL). Later, you update the value with `SET user:session "newdata"` without specifying EX. What happens to the TTL?

- A) The TTL is preserved at the remaining time
- B) The TTL is removed; the key becomes persistent
- C) The TTL resets to 1800 seconds
- D) The SET command fails because the key already has a TTL

<details>
<summary>Answer</summary>

**B) The TTL is removed; the key becomes persistent**

A plain `SET` command without `EX` or `PX` removes any existing TTL on the key. This is a common pitfall. To update the value while preserving the TTL, either include `EX` in the new SET command or use `SET key "newdata" KEEPTTL` (Redis 6.0+). Alternatively, read the TTL first with `TTL key` and reapply it.

</details>

---

## Question 8 - Distributed Lock

You need to implement a distributed lock in Redis to prevent multiple instances from processing the same task simultaneously. Which Redis command provides atomic lock acquisition?

- A) `SET lock_key "owner" NX EX 30`
- B) `GET lock_key` followed by `SET lock_key "owner"`
- C) `HSET locks task_id "owner"`
- D) `LPUSH lock_queue "owner"`

<details>
<summary>Answer</summary>

**A) `SET lock_key "owner" NX EX 30`**

`SET key value NX EX ttl` atomically sets the key only if it does not exist (NX) with a TTL to prevent deadlocks. This is the standard Redis distributed lock pattern (Redlock). Option B has a race condition between GET and SET. HSET does not support NX behavior. LPUSH is not suitable for mutual exclusion.

</details>

---

## Question 9 - Azure SSL Configuration

You deploy an Azure Cache for Redis Standard tier instance. A developer tries to connect on port 6379 and the connection is refused. What is the issue?

- A) Standard tier does not support client connections
- B) The firewall is blocking port 6379
- C) Non-SSL port (6379) is disabled by default; the SSL port is 6380
- D) The access key is incorrect

<details>
<summary>Answer</summary>

**C) Non-SSL port (6379) is disabled by default; the SSL port is 6380**

Azure Cache for Redis disables the non-SSL port (6379) by default for security. Clients must connect on port 6380 with TLS enabled. The non-SSL port can be enabled in the settings, but this is not recommended for production. The connection string should include `ssl=True` and use port 6380.

</details>

---

## Question 10 - abortConnect Setting

Your application uses StackExchange.Redis with default settings. During deployment, Redis is temporarily unavailable for 30 seconds. The application throws an exception on startup and fails to start. How do you fix this?

- A) Increase `connectTimeout` to 60000
- B) Set `abortConnect=False` in the connection string
- C) Add retry logic around the connection creation
- D) Switch to a higher Redis tier

<details>
<summary>Answer</summary>

**B) Set `abortConnect=False` in the connection string**

By default, `abortConnect` is `True`, which causes `ConnectionMultiplexer.Connect()` to throw an exception if the initial connection fails. Setting `abortConnect=False` allows the multiplexer to be created even when Redis is temporarily unavailable — it will reconnect automatically when Redis comes back online. This is the recommended production setting.

</details>
```

### Step 4.5 — Write `04-azure-managed-redis/01-redis-data-operations/hands-on-lab.md`

- [ ] Create `04-azure-managed-redis/01-redis-data-operations/hands-on-lab.md`

```markdown
# Hands-On Labs - Redis Data Operations

## Prerequisites

- An active Azure subscription
- Azure CLI installed and configured (`az login`)
- redis-cli installed (or use Azure Cloud Shell)
- .NET 8 SDK installed
- A terminal (bash or zsh)

### Initial Setup

```bash
# Set variables
RESOURCE_GROUP="ai200-redis-lab"
LOCATION="eastus"
REDIS_NAME="ai200redis$RANDOM"

# Create the resource group
az group create --name $RESOURCE_GROUP --location $LOCATION
```

**Expected output:**
```json
{
  "id": "/subscriptions/.../resourceGroups/ai200-redis-lab",
  "location": "eastus",
  "name": "ai200-redis-lab",
  "properties": { "provisioningState": "Succeeded" }
}
```

---

## Lab 1: Provision and Connect to Redis

### Objective

Create an Azure Cache for Redis instance and verify connectivity.

### Step 1.1: Create Azure Cache for Redis

```bash
# Create a Standard tier Redis (takes 5-15 minutes)
az redis create \
  --resource-group $RESOURCE_GROUP \
  --name $REDIS_NAME \
  --location $LOCATION \
  --sku Standard \
  --vm-size c1 \
  --enable-non-ssl-port false
```

**Expected output (truncated):**
```json
{
  "hostName": "ai200redis12345.redis.cache.windows.net",
  "name": "ai200redis12345",
  "port": 6379,
  "provisioningState": "Succeeded",
  "sku": { "capacity": 1, "family": "C", "name": "Standard" },
  "sslPort": 6380
}
```

### Step 1.2: Get Connection Details

```bash
# Get the hostname
REDIS_HOST=$(az redis show --resource-group $RESOURCE_GROUP --name $REDIS_NAME \
  --query hostName --output tsv)

# Get the primary access key
REDIS_KEY=$(az redis list-keys --resource-group $RESOURCE_GROUP --name $REDIS_NAME \
  --query primaryKey --output tsv)

echo "Host: $REDIS_HOST"
echo "Port: 6380 (SSL)"
echo "Key: $REDIS_KEY"
```

### Step 1.3: Connect with redis-cli

```bash
# Connect with TLS
redis-cli -h $REDIS_HOST -p 6380 -a "$REDIS_KEY" --tls

# Test the connection
PING
```

**Expected output:**
```
PONG
```

---

## Lab 2: Data Type Operations

### Objective

Practice Redis data type operations using redis-cli.

### Step 2.1: String Operations

```bash
# Set and get strings
SET greeting "Hello, Azure Redis!"
GET greeting

# Counter operations
SET visits 0
INCR visits
INCR visits
INCRBY visits 10
GET visits

# Set with TTL (30 seconds)
SET temp:data "expires soon" EX 30
TTL temp:data
# Wait a few seconds...
TTL temp:data
```

**Expected output:**
```
OK
"Hello, Azure Redis!"
(integer) 1
(integer) 2
(integer) 12
"12"
OK
(integer) 30
(integer) 27
```

### Step 2.2: Hash Operations

```bash
# Store a user profile as a hash
HSET user:1001 name "Alice" email "alice@example.com" role "admin" logins "0"
HGET user:1001 name
HGETALL user:1001

# Increment login count
HINCRBY user:1001 logins 1
HGET user:1001 logins

# Check field existence
HEXISTS user:1001 name
HEXISTS user:1001 phone
```

**Expected output:**
```
(integer) 4
"Alice"
1) "name"
2) "Alice"
3) "email"
4) "alice@example.com"
5) "role"
6) "admin"
7) "logins"
8) "0"
(integer) 1
"1"
(integer) 1
(integer) 0
```

### Step 2.3: List and Set Operations

```bash
# List: task queue
LPUSH tasks "send-email" "process-order" "update-inventory"
LRANGE tasks 0 -1
RPOP tasks
LLEN tasks

# Set: unique tags
SADD article:tags "azure" "redis" "caching" "azure"
SMEMBERS article:tags
SCARD article:tags
SISMEMBER article:tags "redis"
```

**Expected output:**
```
(integer) 3
1) "update-inventory"
2) "process-order"
3) "send-email"
"send-email"
(integer) 2
(integer) 3
1) "caching"
2) "azure"
3) "redis"
(integer) 3
(integer) 1
```

### Step 2.4: Sorted Set Operations

```bash
# Leaderboard
ZADD leaderboard 1500 "Alice" 2300 "Bob" 1800 "Charlie" 2100 "Diana"
ZREVRANGE leaderboard 0 -1 WITHSCORES
ZRANK leaderboard "Charlie"
ZINCRBY leaderboard 500 "Alice"
ZREVRANGE leaderboard 0 2 WITHSCORES
```

**Expected output:**
```
(integer) 4
1) "Bob"
2) "2300"
3) "Diana"
4) "2100"
5) "Charlie"
6) "1800"
7) "Alice"
8) "1500"
(integer) 1
"2000"
1) "Bob"
2) "2300"
3) "Diana"
4) "2100"
5) "Alice"
6) "2000"
```

Type `quit` to exit redis-cli.

---

## Lab 3: C# StackExchange.Redis Application

### Objective

Build a C# application that implements cache-aside pattern with StackExchange.Redis.

### Step 3.1: Create the .NET Project

```bash
mkdir -p /tmp/redis-lab && cd /tmp/redis-lab
dotnet new console -n RedisDataOps
cd RedisDataOps
dotnet add package StackExchange.Redis
dotnet add package System.Text.Json
```

### Step 3.2: Write the Application

Replace the contents of `Program.cs`:

```csharp
using System.Text.Json;
using StackExchange.Redis;

// Connection string — replace with your values
string connectionString = $"{Environment.GetEnvironmentVariable("REDIS_HOST")}:6380," +
    $"password={Environment.GetEnvironmentVariable("REDIS_KEY")}," +
    "ssl=True,abortConnect=False";

Console.WriteLine("Connecting to Redis...");
ConnectionMultiplexer redis = ConnectionMultiplexer.Connect(connectionString);
IDatabase db = redis.GetDatabase();
Console.WriteLine("Connected!");

// === String operations ===
Console.WriteLine("\n--- String Operations ---");
await db.StringSetAsync("greeting", "Hello from C#!", TimeSpan.FromMinutes(5));
string? greeting = await db.StringGetAsync("greeting");
Console.WriteLine($"greeting = {greeting}");

long counter = await db.StringIncrementAsync("page-views", 1);
Console.WriteLine($"page-views = {counter}");

// === Hash operations ===
Console.WriteLine("\n--- Hash Operations ---");
await db.HashSetAsync("product:1", new HashEntry[]
{
    new("name", "Azure Redis Guide"),
    new("price", "29.99"),
    new("category", "books"),
    new("stock", "100")
});
string? productName = await db.HashGetAsync("product:1", "name");
HashEntry[] productFields = await db.HashGetAllAsync("product:1");
Console.WriteLine($"Product: {productName}");
foreach (var field in productFields)
    Console.WriteLine($"  {field.Name} = {field.Value}");

// === Cache-aside pattern ===
Console.WriteLine("\n--- Cache-Aside Pattern ---");
var product = await GetProductAsync(db, "product:42");
Console.WriteLine($"First call (cache miss): {product.Name}");

product = await GetProductAsync(db, "product:42");
Console.WriteLine($"Second call (cache hit): {product.Name}");

// === Sorted set (leaderboard) ===
Console.WriteLine("\n--- Leaderboard ---");
await db.SortedSetAddAsync("scores", "Alice", 1500);
await db.SortedSetAddAsync("scores", "Bob", 2300);
await db.SortedSetAddAsync("scores", "Charlie", 1800);
await db.SortedSetIncrementAsync("scores", "Alice", 700);

var topPlayers = await db.SortedSetRangeByRankWithScoresAsync(
    "scores", 0, 2, Order.Descending);
Console.WriteLine("Top 3:");
for (int i = 0; i < topPlayers.Length; i++)
    Console.WriteLine($"  #{i + 1} {topPlayers[i].Element}: {topPlayers[i].Score}");

// === TTL management ===
Console.WriteLine("\n--- TTL Management ---");
await db.StringSetAsync("temp", "expires-soon", TimeSpan.FromSeconds(60));
TimeSpan? ttl = await db.KeyTimeToLiveAsync("temp");
Console.WriteLine($"TTL for 'temp': {ttl?.TotalSeconds}s");

// Cleanup
await db.KeyDeleteAsync(new RedisKey[] { "greeting", "page-views", "product:1", "product:42", "scores", "temp" });
Console.WriteLine("\nCleanup complete.");
redis.Dispose();

// --- Cache-aside helper ---
static async Task<Product> GetProductAsync(IDatabase db, string key)
{
    string? cached = await db.StringGetAsync(key);
    if (cached != null)
    {
        Console.WriteLine($"  Cache HIT for {key}");
        return JsonSerializer.Deserialize<Product>(cached)!;
    }

    Console.WriteLine($"  Cache MISS for {key} — fetching from 'database'...");
    // Simulate database read
    var product = new Product(key.Split(':')[1], "Sample Product", 19.99m);

    await db.StringSetAsync(
        key,
        JsonSerializer.Serialize(product),
        TimeSpan.FromMinutes(10)
    );

    return product;
}

record Product(string Id, string Name, decimal Price);
```

### Step 3.3: Run the Application

```bash
export REDIS_HOST="ai200redis12345.redis.cache.windows.net"
export REDIS_KEY="your-access-key"
dotnet run
```

**Expected output:**
```
Connecting to Redis...
Connected!

--- String Operations ---
greeting = Hello from C#!
page-views = 1

--- Hash Operations ---
Product: Azure Redis Guide
  name = Azure Redis Guide
  price = 29.99
  category = books
  stock = 100

--- Cache-Aside Pattern ---
  Cache MISS for product:42 — fetching from 'database'...
First call (cache miss): Sample Product
  Cache HIT for product:42
Second call (cache hit): Sample Product

--- Leaderboard ---
Top 3:
  #1 Bob: 2300
  #2 Alice: 2200
  #3 Charlie: 1800

--- TTL Management ---
TTL for 'temp': 60s

Cleanup complete.
```

---

## Cleanup

```bash
# Delete the resource group
az group delete --name $RESOURCE_GROUP --yes --no-wait

# Clean up local files
rm -rf /tmp/redis-lab

echo "Cleanup initiated."
```

---

## Lab Summary

| Lab | Key Skills Practiced |
|-----|---------------------|
| Lab 1 | Azure Cache for Redis provisioning, connection details, redis-cli TLS connection |
| Lab 2 | String, hash, list, set, sorted set operations via redis-cli |
| Lab 3 | StackExchange.Redis C# integration, cache-aside pattern, leaderboard, TTL management |
```

### Step 4.6 — Create `04-azure-managed-redis/01-redis-data-operations/code-examples/RedisDataOperations.cs`

- [ ] Create `04-azure-managed-redis/01-redis-data-operations/code-examples/RedisDataOperations.cs`

```csharp
// =============================================================================
// Redis Data Operations - C# StackExchange.Redis Examples
// NuGet packages required:
//   - StackExchange.Redis
//   - System.Text.Json
// =============================================================================

using System.Text.Json;
using StackExchange.Redis;

namespace RedisDataExamples;

// =============================================================================
// Example 1: Connection Management (Singleton Pattern)
// =============================================================================
public static class RedisConnection
{
    private static readonly Lazy<ConnectionMultiplexer> _lazyConnection =
        new(() =>
        {
            string connectionString =
                "myredis.redis.cache.windows.net:6380," +
                "password=accesskey," +
                "ssl=True," +
                "abortConnect=False," +
                "connectTimeout=5000," +
                "asyncTimeout=5000";

            var connection = ConnectionMultiplexer.Connect(connectionString);

            // Register event handlers for monitoring
            connection.ConnectionFailed += (sender, args) =>
                Console.WriteLine($"Redis connection failed: {args.Exception?.Message}");
            connection.ConnectionRestored += (sender, args) =>
                Console.WriteLine("Redis connection restored.");

            return connection;
        });

    public static ConnectionMultiplexer Instance => _lazyConnection.Value;
    public static IDatabase Database => Instance.GetDatabase();
}

// =============================================================================
// Example 2: Cache-Aside Pattern
// =============================================================================
public class CacheAsideExample
{
    private readonly IDatabase _cache;

    public CacheAsideExample(IDatabase cache) => _cache = cache;

    public async Task<Product?> GetProductAsync(string productId)
    {
        string cacheKey = $"product:{productId}";

        // 1. Check the cache
        string? cached = await _cache.StringGetAsync(cacheKey);
        if (cached != null)
        {
            return JsonSerializer.Deserialize<Product>(cached);
        }

        // 2. Cache miss — fetch from database (simulated)
        Product? product = await FetchFromDatabaseAsync(productId);

        // 3. Populate cache with TTL
        if (product != null)
        {
            await _cache.StringSetAsync(
                cacheKey,
                JsonSerializer.Serialize(product),
                TimeSpan.FromMinutes(30)
            );
        }

        return product;
    }

    public async Task InvalidateCacheAsync(string productId)
    {
        await _cache.KeyDeleteAsync($"product:{productId}");
    }

    private Task<Product?> FetchFromDatabaseAsync(string id)
    {
        // Simulated database read
        return Task.FromResult<Product?>(
            new Product(id, $"Product {id}", 29.99m, "electronics"));
    }
}

public record Product(string Id, string Name, decimal Price, string Category);

// =============================================================================
// Example 3: Write-Through Pattern
// =============================================================================
public class WriteThroughExample
{
    private readonly IDatabase _cache;

    public WriteThroughExample(IDatabase cache) => _cache = cache;

    public async Task UpdateProductAsync(Product product)
    {
        // Write to database first
        await SaveToDatabaseAsync(product);

        // Write to cache immediately (synchronous with DB write)
        string cacheKey = $"product:{product.Id}";
        await _cache.StringSetAsync(
            cacheKey,
            JsonSerializer.Serialize(product),
            TimeSpan.FromMinutes(30)
        );
    }

    private Task SaveToDatabaseAsync(Product product) => Task.CompletedTask;
}

// =============================================================================
// Example 4: Hash-Based Object Storage
// =============================================================================
public class HashStorageExample
{
    private readonly IDatabase _cache;

    public HashStorageExample(IDatabase cache) => _cache = cache;

    public async Task StoreUserProfileAsync(UserProfile profile)
    {
        string key = $"user:{profile.Id}";

        await _cache.HashSetAsync(key, new HashEntry[]
        {
            new("name", profile.Name),
            new("email", profile.Email),
            new("role", profile.Role),
            new("loginCount", profile.LoginCount.ToString()),
            new("lastLogin", profile.LastLogin.ToString("O")),
        });

        await _cache.KeyExpireAsync(key, TimeSpan.FromHours(24));
    }

    public async Task<UserProfile?> GetUserProfileAsync(string userId)
    {
        string key = $"user:{userId}";
        HashEntry[] entries = await _cache.HashGetAllAsync(key);

        if (entries.Length == 0) return null;

        var dict = entries.ToDictionary(
            e => e.Name.ToString(),
            e => e.Value.ToString());

        return new UserProfile(
            userId,
            dict["name"],
            dict["email"],
            dict["role"],
            int.Parse(dict["loginCount"]),
            DateTimeOffset.Parse(dict["lastLogin"])
        );
    }

    public async Task IncrementLoginCountAsync(string userId)
    {
        // Update a single field without reading the entire object
        string key = $"user:{userId}";
        await _cache.HashIncrementAsync(key, "loginCount");
        await _cache.HashSetAsync(key, "lastLogin", DateTimeOffset.UtcNow.ToString("O"));
    }
}

public record UserProfile(
    string Id, string Name, string Email, string Role,
    int LoginCount, DateTimeOffset LastLogin);

// =============================================================================
// Example 5: Sorted Set Leaderboard
// =============================================================================
public class LeaderboardExample
{
    private readonly IDatabase _cache;
    private const string LeaderboardKey = "game:leaderboard";

    public LeaderboardExample(IDatabase cache) => _cache = cache;

    public async Task AddScoreAsync(string player, double score)
    {
        await _cache.SortedSetAddAsync(LeaderboardKey, player, score);
    }

    public async Task IncrementScoreAsync(string player, double increment)
    {
        await _cache.SortedSetIncrementAsync(LeaderboardKey, player, increment);
    }

    public async Task<SortedSetEntry[]> GetTopPlayersAsync(int count = 10)
    {
        return await _cache.SortedSetRangeByRankWithScoresAsync(
            LeaderboardKey, 0, count - 1, Order.Descending) ?? Array.Empty<SortedSetEntry>();
    }

    public async Task<long?> GetPlayerRankAsync(string player)
    {
        // Returns 0-based rank (0 = highest score)
        return await _cache.SortedSetRankAsync(
            LeaderboardKey, player, Order.Descending);
    }

    public async Task<double?> GetPlayerScoreAsync(string player)
    {
        return await _cache.SortedSetScoreAsync(LeaderboardKey, player);
    }
}

// =============================================================================
// Example 6: Distributed Lock
// =============================================================================
public class DistributedLockExample
{
    private readonly IDatabase _cache;

    public DistributedLockExample(IDatabase cache) => _cache = cache;

    public async Task<bool> AcquireLockAsync(
        string resource, string owner, TimeSpan expiry)
    {
        string lockKey = $"lock:{resource}";

        // SET key value NX EX seconds (atomic)
        return await _cache.StringSetAsync(
            lockKey, owner, expiry, When.NotExists);
    }

    public async Task<bool> ReleaseLockAsync(string resource, string owner)
    {
        string lockKey = $"lock:{resource}";

        // Only release if we are the owner (Lua script for atomicity)
        string luaScript = @"
            if redis.call('GET', KEYS[1]) == ARGV[1] then
                return redis.call('DEL', KEYS[1])
            else
                return 0
            end";

        var result = await _cache.ScriptEvaluateAsync(
            luaScript,
            new RedisKey[] { lockKey },
            new RedisValue[] { owner });

        return (int)result == 1;
    }

    public async Task DoWorkWithLockAsync(string resource)
    {
        string owner = Guid.NewGuid().ToString();

        if (await AcquireLockAsync(resource, owner, TimeSpan.FromSeconds(30)))
        {
            try
            {
                Console.WriteLine($"Lock acquired for {resource}");
                // Do exclusive work...
                await Task.Delay(1000);
            }
            finally
            {
                await ReleaseLockAsync(resource, owner);
                Console.WriteLine($"Lock released for {resource}");
            }
        }
        else
        {
            Console.WriteLine($"Could not acquire lock for {resource}");
        }
    }
}
```

### Step 4.7 — Commit Redis Data Operations

- [ ] Stage and commit all files in `04-azure-managed-redis/01-redis-data-operations/`:

```bash
git add 04-azure-managed-redis/01-redis-data-operations/
git commit -m "Add Redis Data Operations study content (AI-200 Chunk 3)

Complete 5-file treatment covering Azure Managed Redis tiers, caching
strategies (cache-aside, write-through, write-behind), Redis data types,
TTL management, and StackExchange.Redis C# integration."
```

---

## Task Block 5: Redis Event Messaging (C#)

### Step 5.1 — Write `04-azure-managed-redis/02-redis-event-messaging/README.md`

- [ ] Replace the placeholder README at `04-azure-managed-redis/02-redis-event-messaging/README.md`

```markdown
# Redis Event Messaging

## Learning Path 4: Azure Managed Redis

### Overview

This module covers Redis as an event messaging platform using pub/sub and Redis Streams. You must understand the pub/sub pattern for fire-and-forget messaging, Redis Streams for durable event processing with consumer groups, message acknowledgment, dead-letter handling, and StackExchange.Redis subscriber patterns.

### Learning Objectives

After completing this module, you should be able to:

- Implement Redis pub/sub for real-time messaging
- Create and manage Redis Streams for durable event processing
- Configure consumer groups for parallel message consumption
- Handle message acknowledgment and pending message recovery
- Implement dead-letter handling for failed messages
- Use StackExchange.Redis for pub/sub and Streams in C#

### Exam Relevance

This topic falls under **"Implement event-driven solutions"** within the AI-200 data tier. Expect 2-3 questions covering:

- Pub/sub vs Streams: when to use each
- Consumer group configuration and behavior
- Message acknowledgment and redelivery
- Dead-letter pattern implementation

### Microsoft Learn Resources

| Resource | Link |
|----------|------|
| Redis pub/sub | https://redis.io/docs/interact/pubsub/ |
| Redis Streams | https://redis.io/docs/data-types/streams/ |
| StackExchange.Redis pub/sub | https://stackexchange.github.io/StackExchange.Redis/PubSubOrder |

### Study Materials in This Module

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes for Redis event messaging |
| [cheat-sheet.md](cheat-sheet.md) | Pub/sub and Streams command reference, patterns |
| [practice-questions.md](practice-questions.md) | 10 exam-style practice questions with explanations |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step labs: pub/sub, Streams, consumer groups |
| [code-examples/](code-examples/) | C# StackExchange.Redis messaging examples |
```

### Step 5.2 — Write `04-azure-managed-redis/02-redis-event-messaging/notes.md`

- [ ] Create `04-azure-managed-redis/02-redis-event-messaging/notes.md`

```markdown
# Redis Event Messaging - Study Notes

## 1. Redis Pub/Sub

### How Pub/Sub Works

Redis pub/sub is a fire-and-forget messaging system. Publishers send messages to channels. Subscribers receive messages from channels they are subscribed to in real time.

```
Publisher ──PUBLISH channel msg──▶ Redis Server ──▶ Subscriber A (on channel)
                                                 ──▶ Subscriber B (on channel)
```

### Key Characteristics

| Characteristic | Description |
|---------------|-------------|
| **Delivery guarantee** | At-most-once (fire-and-forget) |
| **Persistence** | None — messages are not stored |
| **Offline subscribers** | Miss all messages published while disconnected |
| **Pattern matching** | Subscribers can match channels by pattern (e.g., `news.*`) |
| **Performance** | Very fast — O(N+M) where N=subscribers and M=patterns |
| **Backpressure** | None — slow subscribers may lose messages |

**Exam tip:** Redis pub/sub provides NO delivery guarantees. If a subscriber is offline or slow, messages are lost. For durable messaging with acknowledgment, use Redis Streams instead.

### Pub/Sub Commands

```bash
# Subscribe to a channel
SUBSCRIBE notifications

# Subscribe to a pattern (glob-style)
PSUBSCRIBE news.*

# Publish a message to a channel
PUBLISH notifications "New order received"

# Unsubscribe
UNSUBSCRIBE notifications
PUNSUBSCRIBE news.*

# List active channels
PUBSUB CHANNELS
PUBSUB CHANNELS news.*

# Count subscribers on a channel
PUBSUB NUMSUB notifications
```

### Pub/Sub with StackExchange.Redis

```csharp
ConnectionMultiplexer redis = ConnectionMultiplexer.Connect("...");
ISubscriber sub = redis.GetSubscriber();

// Subscribe to a channel
await sub.SubscribeAsync(RedisChannel.Literal("notifications"), (channel, message) =>
{
    Console.WriteLine($"Received on {channel}: {message}");
});

// Subscribe to a pattern
await sub.SubscribeAsync(RedisChannel.Pattern("orders.*"), (channel, message) =>
{
    Console.WriteLine($"Order event on {channel}: {message}");
});

// Publish a message
await sub.PublishAsync(RedisChannel.Literal("notifications"), "Hello subscribers!");
```

### Pub/Sub Use Cases

| Use Case | Description |
|----------|-------------|
| Real-time notifications | Push updates to connected clients |
| Chat systems | Broadcast messages to room participants |
| Cache invalidation | Notify app instances to evict stale cache entries |
| Configuration updates | Broadcast config changes to all instances |
| Live dashboards | Stream real-time metrics to dashboards |

---

## 2. Redis Streams

### What are Redis Streams?

Redis Streams is a durable, append-only log data structure that supports consumer groups, message acknowledgment, and message replay. It is Redis's answer to Apache Kafka for event streaming.

### Streams vs Pub/Sub

| Feature | Pub/Sub | Streams |
|---------|---------|---------|
| **Delivery guarantee** | At-most-once | At-least-once (with ACK) |
| **Message persistence** | None | Persisted until explicitly deleted |
| **Consumer groups** | No | Yes |
| **Message replay** | No | Yes (read from any position) |
| **Acknowledgment** | No | Yes (XACK) |
| **Offline consumers** | Miss messages | Read from last position |
| **Backpressure** | None | Consumer controls read rate |
| **Ordering** | No guarantee | Strictly ordered (by ID) |

**Exam tip:** Use pub/sub for fire-and-forget real-time notifications. Use Streams when you need message durability, consumer groups, acknowledgment, or replay capability.

### Stream Message IDs

Each message has a unique ID in the format `<timestamp>-<sequence>`:
- `1700000000000-0` — Unix timestamp in milliseconds + sequence number
- Auto-generated with `*` or explicitly set
- IDs are always increasing, guaranteeing strict ordering

### Basic Stream Operations

```bash
# Add a message to a stream
XADD orders * customer "Alice" product "Widget" quantity "3"
# Returns: "1700000000000-0"

# Add with max length (capped stream)
XADD orders MAXLEN ~ 1000 * customer "Bob" product "Gadget" quantity "1"

# Read messages (from beginning)
XRANGE orders - +
# - = minimum ID, + = maximum ID

# Read last 5 messages
XREVRANGE orders + - COUNT 5

# Read messages newer than a specific ID
XRANGE orders 1700000000000-0 + COUNT 10

# Get stream length
XLEN orders

# Delete a message
XDEL orders 1700000000000-0

# Trim stream to max length
XTRIM orders MAXLEN ~ 1000
```

---

## 3. Consumer Groups

### What are Consumer Groups?

Consumer groups allow multiple consumers to cooperatively process messages from a stream. Each message is delivered to exactly one consumer in the group, enabling parallel processing.

```
Stream: orders
  ├── Consumer Group: "order-processors"
  │     ├── Consumer A → processes message 1, 4, 7
  │     ├── Consumer B → processes message 2, 5, 8
  │     └── Consumer C → processes message 3, 6, 9
  └── Consumer Group: "analytics"
        └── Consumer D → processes ALL messages (different group)
```

### Consumer Group Commands

```bash
# Create a consumer group
# $ = start from new messages only
# 0 = start from the beginning of the stream
XGROUP CREATE orders order-processors $ MKSTREAM

# Read messages as a consumer in a group
# > means "give me new messages not yet delivered to this consumer"
XREADGROUP GROUP order-processors consumer-1 COUNT 5 BLOCK 2000 STREAMS orders >

# Acknowledge a message (mark as processed)
XACK orders order-processors 1700000000000-0

# View pending messages (delivered but not acknowledged)
XPENDING orders order-processors
XPENDING orders order-processors - + 10

# Claim pending messages from a failed consumer
# Claim messages idle for more than 60 seconds
XCLAIM orders order-processors consumer-2 60000 1700000000000-0

# Auto-claim (Redis 6.2+): claim and read in one step
XAUTOCLAIM orders order-processors consumer-2 60000 0-0 COUNT 10

# Delete a consumer from the group
XGROUP DELCONSUMER orders order-processors consumer-1

# Delete the consumer group
XGROUP DESTROY orders order-processors

# View consumer group info
XINFO GROUPS orders
XINFO CONSUMERS orders order-processors
XINFO STREAM orders
```

### Consumer Group Delivery Semantics

| Scenario | Behavior |
|----------|----------|
| `XREADGROUP ... >` | Delivers new messages not yet seen by this consumer |
| Consumer reads but does not XACK | Message stays in Pending Entries List (PEL) |
| Consumer crashes | Pending messages can be claimed by another consumer |
| `XCLAIM` after idle timeout | Reassigns ownership of a pending message |
| `XACK` after processing | Removes message from PEL; marks as done |

**Exam tip:** The Pending Entries List (PEL) tracks all delivered but unacknowledged messages. If a consumer crashes, another consumer can claim its pending messages with `XCLAIM` or `XAUTOCLAIM`. This is how Redis Streams achieves at-least-once delivery.

---

## 4. Message Acknowledgment

### The ACK Workflow

```
1. Consumer reads message with XREADGROUP → message enters PEL
2. Consumer processes the message
3. Consumer sends XACK → message removed from PEL
4. If consumer crashes before XACK:
   a. Message stays in PEL
   b. Another consumer claims it with XCLAIM
   c. That consumer processes and ACKs it
```

### Monitoring Pending Messages

```bash
# Summary: count, min/max ID, consumers with pending counts
XPENDING orders order-processors

# Detailed: specific pending messages
XPENDING orders order-processors - + 10
# Returns: message-id, consumer-name, idle-time-ms, delivery-count

# Check how many times a message has been delivered
XPENDING orders order-processors - + 10 consumer-1
```

**Exam tip:** The delivery count in XPENDING increases each time a message is claimed or redelivered. If a message has been delivered many times without being acknowledged, it likely indicates a poison message that should be sent to a dead-letter queue.

---

## 5. Dead-Letter Handling

### The Dead-Letter Pattern

Messages that fail processing repeatedly (poison messages) should be moved to a dead-letter stream rather than retried indefinitely.

```
1. Read message from main stream
2. Process message
3. If processing fails:
   a. Increment retry counter
   b. If retries > threshold:
      - XADD to dead-letter stream
      - XACK the original message (remove from PEL)
   c. Else: leave in PEL for reprocessing
```

### Implementation in Redis

```bash
# Check delivery count for pending messages
XPENDING orders order-processors - + 100

# Messages with high delivery count (e.g., > 3) are poison messages
# Move to dead-letter stream
XADD dead-letters * original-stream "orders" original-id "1700000000000-0" reason "processing-failed" payload "..."

# Acknowledge the poison message from the original stream
XACK orders order-processors 1700000000000-0
```

---

## 6. StackExchange.Redis Streams API

### Producer

```csharp
IDatabase db = redis.GetDatabase();

// Add a message to a stream
var messageId = await db.StreamAddAsync("orders", new NameValueEntry[]
{
    new("customer", "Alice"),
    new("product", "Widget"),
    new("quantity", "3"),
    new("timestamp", DateTimeOffset.UtcNow.ToString("O"))
});
Console.WriteLine($"Message added: {messageId}");

// Add with max length (cap the stream)
await db.StreamAddAsync("orders", new NameValueEntry[]
{
    new("customer", "Bob"),
    new("product", "Gadget"),
    new("quantity", "1")
}, maxLength: 10000, useApproximateMaxLength: true);
```

### Consumer Group Setup

```csharp
// Create a consumer group (starting from new messages)
try
{
    await db.StreamCreateConsumerGroupAsync("orders", "order-processors", "$");
}
catch (RedisServerException ex) when (ex.Message.Contains("BUSYGROUP"))
{
    // Group already exists — safe to ignore
}
```

### Consumer

```csharp
string consumerName = $"consumer-{Environment.MachineName}";

while (true)
{
    // Read new messages (block for 2 seconds)
    var entries = await db.StreamReadGroupAsync(
        "orders", "order-processors", consumerName,
        ">", count: 10);

    if (entries.Length == 0)
    {
        await Task.Delay(100);
        continue;
    }

    foreach (var entry in entries)
    {
        try
        {
            // Process the message
            var fields = entry.Values.ToDictionary(
                v => v.Name.ToString(),
                v => v.Value.ToString());

            Console.WriteLine($"Processing order: {fields["customer"]} - {fields["product"]}");

            // Acknowledge successful processing
            await db.StreamAcknowledgeAsync("orders", "order-processors", entry.Id);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to process {entry.Id}: {ex.Message}");
            // Message stays in PEL for retry or dead-letter handling
        }
    }
}
```

### Pending Message Recovery

```csharp
// Check for pending messages idle for more than 60 seconds
var pendingInfo = await db.StreamPendingMessagesAsync(
    "orders", "order-processors", 10, RedisValue.Null);

foreach (var pending in pendingInfo)
{
    if (pending.IdleTimeInMilliseconds > 60000)
    {
        // Claim the message
        var claimed = await db.StreamClaimAsync(
            "orders", "order-processors", consumerName,
            60000, new RedisValue[] { pending.MessageId });

        foreach (var msg in claimed)
        {
            if (pending.DeliveryCount > 3)
            {
                // Dead-letter: too many retries
                await db.StreamAddAsync("dead-letters", new NameValueEntry[]
                {
                    new("original-id", msg.Id.ToString()),
                    new("reason", "max-retries-exceeded"),
                });
                await db.StreamAcknowledgeAsync("orders", "order-processors", msg.Id);
            }
            else
            {
                // Retry processing
                Console.WriteLine($"Retrying message {msg.Id}");
            }
        }
    }
}
```
```

### Step 5.3 — Write `04-azure-managed-redis/02-redis-event-messaging/cheat-sheet.md`

- [ ] Create `04-azure-managed-redis/02-redis-event-messaging/cheat-sheet.md`

```markdown
# Cheat Sheet - Redis Event Messaging

## Pub/Sub Commands

```bash
# Subscribe (blocks the client)
SUBSCRIBE channel1 channel2
PSUBSCRIBE news.*                    # Pattern subscribe

# Publish
PUBLISH channel1 "message payload"

# Unsubscribe
UNSUBSCRIBE channel1
PUNSUBSCRIBE news.*

# Introspection
PUBSUB CHANNELS                      # List active channels
PUBSUB CHANNELS news.*               # List matching channels
PUBSUB NUMSUB channel1               # Subscriber count
```

## Stream Commands

### Producing

```bash
XADD stream * field1 val1 field2 val2     # Add message (auto ID)
XADD stream MAXLEN ~ 1000 * f1 v1        # Add with cap
XADD stream 1700000000000-0 f1 v1        # Explicit ID
```

### Reading

```bash
XRANGE stream - +                         # All messages
XRANGE stream 1700000000000-0 + COUNT 10  # From ID, limit 10
XREVRANGE stream + - COUNT 5              # Last 5 messages
XLEN stream                               # Stream length
XINFO STREAM stream                       # Stream info
```

### Consumer Groups

```bash
# Create group ($ = new msgs, 0 = from start)
XGROUP CREATE stream group-name $ MKSTREAM
XGROUP CREATE stream group-name 0

# Read as consumer
XREADGROUP GROUP group-name consumer-name COUNT 10 BLOCK 2000 STREAMS stream >

# Acknowledge
XACK stream group-name message-id

# Pending messages
XPENDING stream group-name                # Summary
XPENDING stream group-name - + 10        # Details

# Claim idle messages
XCLAIM stream group-name consumer-name 60000 message-id
XAUTOCLAIM stream group-name consumer-name 60000 0-0 COUNT 10

# Admin
XGROUP DELCONSUMER stream group-name consumer-name
XGROUP DESTROY stream group-name
XINFO GROUPS stream
XINFO CONSUMERS stream group-name
```

### Maintenance

```bash
XDEL stream message-id                    # Delete specific message
XTRIM stream MAXLEN ~ 1000               # Trim to ~1000 entries
XTRIM stream MINID ~ 1700000000000-0     # Trim by ID
```

## C# StackExchange.Redis Snippets

### Pub/Sub

```csharp
ISubscriber sub = redis.GetSubscriber();

// Subscribe
await sub.SubscribeAsync(RedisChannel.Literal("channel"), (ch, msg) =>
    Console.WriteLine($"{ch}: {msg}"));

// Pattern subscribe
await sub.SubscribeAsync(RedisChannel.Pattern("orders.*"), (ch, msg) =>
    Console.WriteLine($"{ch}: {msg}"));

// Publish
await sub.PublishAsync(RedisChannel.Literal("channel"), "hello");

// Unsubscribe
await sub.UnsubscribeAsync(RedisChannel.Literal("channel"));
```

### Streams

```csharp
IDatabase db = redis.GetDatabase();

// Add message
var id = await db.StreamAddAsync("stream", new NameValueEntry[] {
    new("key", "value") });

// Create consumer group
await db.StreamCreateConsumerGroupAsync("stream", "group", "$");

// Read as consumer
var msgs = await db.StreamReadGroupAsync("stream", "group", "consumer", ">", count: 10);

// Acknowledge
await db.StreamAcknowledgeAsync("stream", "group", messageId);

// Read pending
var pending = await db.StreamPendingMessagesAsync("stream", "group", 10, RedisValue.Null);

// Claim
var claimed = await db.StreamClaimAsync("stream", "group", "consumer", 60000,
    new RedisValue[] { messageId });

// Stream length
long len = await db.StreamLengthAsync("stream");

// Trim
await db.StreamTrimAsync("stream", 1000, useApproximateMaxLength: true);
```

---

## Pub/Sub vs Streams Decision Matrix

| Question | Pub/Sub | Streams |
|----------|---------|---------|
| Need delivery guarantee? | No | Yes |
| Need message persistence? | No | Yes |
| Need consumer groups? | No | Yes |
| Need message replay? | No | Yes |
| Fire-and-forget OK? | Yes | - |
| Real-time notification? | Yes | Possible |
| Cache invalidation? | Yes | Overkill |
| Order processing? | No | Yes |
| Event sourcing? | No | Yes |

---

## Consumer Group Lifecycle

```
1. XGROUP CREATE stream group $ MKSTREAM
2. XREADGROUP GROUP group consumer > COUNT 10
3. Process message
4. XACK stream group message-id
5. If consumer crashes:
   - XPENDING to find idle messages
   - XCLAIM to reassign to healthy consumer
   - If delivery count > threshold:
     - XADD dead-letters ...
     - XACK original message
```

---

## Common Exam Gotchas

1. **Pub/sub messages are NOT persisted.** Offline subscribers miss everything.
2. **Pub/sub has no acknowledgment.** You cannot know if a subscriber processed the message.
3. **Streams persist messages** until explicitly deleted or trimmed.
4. **`>` in XREADGROUP** means "new messages not yet delivered to me."
5. **`0` in XREADGROUP** means "re-read my pending messages" (for recovery).
6. **XACK removes from PEL**, not from the stream. The message stays in the stream.
7. **XDEL removes from the stream** but does not affect PEL entries.
8. **Consumer groups are independent.** Each group gets its own copy of each message.
9. **XCLAIM requires idle time** — you specify how long a message must be idle before claiming.
10. **Stream IDs are monotonically increasing** — timestamp + sequence ensures strict ordering.
```

### Step 5.4 — Write `04-azure-managed-redis/02-redis-event-messaging/practice-questions.md`

- [ ] Create `04-azure-managed-redis/02-redis-event-messaging/practice-questions.md`

```markdown
# Practice Questions - Redis Event Messaging

## Question 1 - Pub/Sub vs Streams

Your application processes online orders. Each order must be processed exactly once, and no orders can be lost even if a processing node crashes. Which Redis messaging feature should you use?

- A) Pub/sub with a dedicated subscriber
- B) Redis Streams with consumer groups
- C) Pub/sub with pattern matching
- D) Redis Lists with LPUSH/RPOP

<details>
<summary>Answer</summary>

**B) Redis Streams with consumer groups**

Redis Streams with consumer groups provide at-least-once delivery with message acknowledgment. If a consumer crashes, pending messages can be claimed by another consumer. Pub/sub is fire-and-forget with no delivery guarantee — messages are lost if the subscriber is offline. Redis Lists could work as a simple queue but lack consumer groups, acknowledgment, and message replay.

</details>

---

## Question 2 - Consumer Group Behavior

You have a stream with a consumer group containing three consumers (A, B, C). Consumer B crashes. What happens to the messages that were delivered to Consumer B but not acknowledged?

- A) The messages are automatically redelivered to Consumer A or C
- B) The messages remain in the Pending Entries List (PEL) until another consumer claims them
- C) The messages are permanently lost
- D) The messages are moved to a dead-letter queue automatically

<details>
<summary>Answer</summary>

**B) The messages remain in the Pending Entries List (PEL) until another consumer claims them**

Redis does not automatically redeliver messages. Unacknowledged messages stay in the PEL, assigned to Consumer B. Another consumer must explicitly claim them using `XCLAIM` or `XAUTOCLAIM` after a specified idle time. There is no built-in dead-letter queue — you must implement that pattern yourself.

</details>

---

## Question 3 - Message Acknowledgment

A consumer reads a message from a stream using `XREADGROUP`, processes it, but does NOT send `XACK`. What is the state of that message?

- A) The message is deleted from the stream
- B) The message is in the Pending Entries List, assigned to this consumer
- C) The message is automatically redelivered to another consumer
- D) The message is moved back to the undelivered pool

<details>
<summary>Answer</summary>

**B) The message is in the Pending Entries List, assigned to this consumer**

Without `XACK`, the message remains in the PEL, showing as pending for this specific consumer. The message still exists in the stream. It will not be delivered to another consumer unless explicitly claimed with `XCLAIM`. The next time this consumer reads with `XREADGROUP ... 0`, it will see its pending messages again.

</details>

---

## Question 4 - Pub/Sub Offline Subscribers

Your application uses Redis pub/sub for real-time notifications. During a deployment, all subscriber instances are restarted (offline for 30 seconds). What happens to messages published during this window?

- A) Messages are queued in Redis and delivered when subscribers reconnect
- B) Messages are permanently lost
- C) Messages are stored in the channel's buffer for 60 seconds
- D) Messages are written to a dead-letter channel

<details>
<summary>Answer</summary>

**B) Messages are permanently lost**

Redis pub/sub is fire-and-forget. Messages published to a channel are delivered only to currently connected subscribers. If no subscribers are connected, the messages are discarded immediately. There is no buffering, queuing, or dead-letter mechanism for pub/sub. For durable messaging, use Redis Streams.

</details>

---

## Question 5 - Stream Starting Position

You create a consumer group with `XGROUP CREATE orders processors $`. A new consumer joins the group and reads with `XREADGROUP GROUP processors consumer-1 COUNT 10 STREAMS orders >`. There are 100 existing messages in the stream. How many messages does the consumer receive?

- A) 100 (all existing messages)
- B) 0 (only new messages after group creation)
- C) 10 (limited by COUNT)
- D) Depends on the consumer's last acknowledged message

<details>
<summary>Answer</summary>

**B) 0 (only new messages after group creation)**

The `$` in `XGROUP CREATE` sets the group's starting position to the end of the stream — only messages added after the group was created will be delivered. To process existing messages, use `0` instead of `$` when creating the group. The `>` in XREADGROUP means "new messages not yet delivered to me," and since no messages were added after group creation, the result is empty.

</details>

---

## Question 6 - XCLAIM Usage

A consumer in your group has been unresponsive for 5 minutes. You want to reassign its pending messages to a healthy consumer. Which command should you use?

- A) `XREADGROUP GROUP mygroup healthy-consumer COUNT 10 STREAMS orders 0`
- B) `XCLAIM orders mygroup healthy-consumer 300000 <message-ids>`
- C) `XACK orders mygroup <message-ids>` followed by `XADD`
- D) `XDEL orders <message-ids>` and republish

<details>
<summary>Answer</summary>

**B) `XCLAIM orders mygroup healthy-consumer 300000 <message-ids>`**

`XCLAIM` transfers ownership of pending messages from one consumer to another. The `300000` parameter (milliseconds) ensures only messages idle for at least 5 minutes are claimed. Option A reads the consumer's own pending messages, not another consumer's. Options C and D would lose the original message context and delivery tracking.

</details>

---

## Question 7 - Dead-Letter Pattern

You check `XPENDING` and find a message with a delivery count of 10. The message has been claimed and retried by multiple consumers but always fails processing. What should you do?

- A) Keep retrying — it will eventually succeed
- B) Delete the message from the stream with XDEL
- C) Move it to a dead-letter stream with XADD, then XACK the original
- D) Increase the consumer group's idle timeout

<details>
<summary>Answer</summary>

**C) Move it to a dead-letter stream with XADD, then XACK the original**

A message that repeatedly fails processing is a poison message. The best practice is to move it to a dead-letter stream (for later investigation) and acknowledge it in the original stream to stop retries. Simply deleting it (B) loses the message data. Retrying indefinitely (A) wastes resources. Adjusting the timeout (D) does not fix the underlying problem.

</details>

---

## Question 8 - Multiple Consumer Groups

You have a stream `events` with two consumer groups: `processors` and `analytics`. When a new message is added to the stream, which groups receive it?

- A) Only `processors` (first created group)
- B) Only `analytics` (last created group)
- C) Both groups independently — each group gets its own copy
- D) The message is load-balanced between the two groups

<details>
<summary>Answer</summary>

**C) Both groups independently — each group gets its own copy**

Each consumer group maintains its own read position and PEL. When a message is added to the stream, it becomes available to all consumer groups independently. Within each group, the message is delivered to exactly one consumer. This allows different services (processing and analytics) to consume the same stream for different purposes.

</details>

---

## Question 9 - Pub/Sub Pattern Matching

You subscribe with `PSUBSCRIBE orders.*`. A publisher sends a message to channel `orders.created`. Your subscriber also has a direct subscription to `orders.created` via `SUBSCRIBE orders.created`. How many times do you receive the message?

- A) Once
- B) Twice (once from each subscription)
- C) Zero (pattern and direct subscriptions conflict)
- D) Depends on the Redis version

<details>
<summary>Answer</summary>

**B) Twice (once from each subscription)**

If a message matches both a pattern subscription and a direct subscription, the subscriber receives the message twice — once for each matching subscription. This is a common gotcha. Avoid overlapping pattern and direct subscriptions on the same client to prevent duplicate processing.

</details>

---

## Question 10 - Stream Trimming

Your stream `events` grows to 10 million messages. You want to keep only the last 100,000 messages. Which command should you use?

- A) `XDEL events` with all old message IDs
- B) `XTRIM events MAXLEN ~ 100000`
- C) `XGROUP DESTROY events mygroup` and recreate
- D) Delete the stream with `DEL events` and recreate it

<details>
<summary>Answer</summary>

**B) `XTRIM events MAXLEN ~ 100000`**

`XTRIM` with `MAXLEN` removes the oldest messages to keep the stream at approximately the specified length. The `~` allows Redis to trim efficiently without being exact (it may keep slightly more than 100,000). XDEL requires knowing specific message IDs and is not practical for bulk trimming. Deleting the stream or consumer group would lose all configuration and pending state.

</details>
```

### Step 5.5 — Write `04-azure-managed-redis/02-redis-event-messaging/hands-on-lab.md`

- [ ] Create `04-azure-managed-redis/02-redis-event-messaging/hands-on-lab.md`

```markdown
# Hands-On Labs - Redis Event Messaging

## Prerequisites

- Running Azure Cache for Redis from the Data Operations lab (or create a new one)
- redis-cli installed
- .NET 8 SDK installed

### Initial Setup

```bash
# Reuse from previous lab or set:
REDIS_HOST="ai200redis12345.redis.cache.windows.net"
REDIS_KEY="your-access-key"
```

---

## Lab 1: Redis Pub/Sub

### Objective

Demonstrate pub/sub messaging with publishers and subscribers.

### Step 1.1: Open Two redis-cli Sessions

In **Terminal 1** (subscriber):

```bash
redis-cli -h $REDIS_HOST -p 6380 -a "$REDIS_KEY" --tls
```

```bash
SUBSCRIBE notifications
```

**Expected output:**
```
Reading messages... (press Ctrl-C to quit)
1) "subscribe"
2) "notifications"
3) (integer) 1
```

In **Terminal 2** (publisher):

```bash
redis-cli -h $REDIS_HOST -p 6380 -a "$REDIS_KEY" --tls
```

```bash
PUBLISH notifications "Order #1001 received"
PUBLISH notifications "Order #1002 received"
PUBLISH notifications "Payment processed for #1001"
```

### Step 1.2: Observe Messages in Terminal 1

**Expected output in Terminal 1:**
```
1) "message"
2) "notifications"
3) "Order #1001 received"
1) "message"
2) "notifications"
3) "Order #1002 received"
1) "message"
2) "notifications"
3) "Payment processed for #1001"
```

Press Ctrl+C in Terminal 1 to unsubscribe.

### Step 1.3: Pattern Subscribe

In Terminal 1:

```bash
PSUBSCRIBE orders.*
```

In Terminal 2:

```bash
PUBLISH orders.created "New order from Alice"
PUBLISH orders.shipped "Order #1001 shipped"
PUBLISH orders.cancelled "Order #1002 cancelled"
PUBLISH payments.received "Payment $50"
```

**Expected output in Terminal 1** (only `orders.*` messages):
```
1) "pmessage"
2) "orders.*"
3) "orders.created"
4) "New order from Alice"
1) "pmessage"
2) "orders.*"
3) "orders.shipped"
4) "Order #1001 shipped"
1) "pmessage"
2) "orders.*"
3) "orders.cancelled"
4) "Order #1002 cancelled"
```

Note: The `payments.received` message was NOT received because it does not match the pattern.

---

## Lab 2: Redis Streams with Consumer Groups

### Objective

Create a stream, set up consumer groups, and process messages with acknowledgment.

### Step 2.1: Add Messages to a Stream

In redis-cli:

```bash
XADD orders * customer "Alice" product "Widget" quantity "3" status "new"
XADD orders * customer "Bob" product "Gadget" quantity "1" status "new"
XADD orders * customer "Charlie" product "Doohickey" quantity "5" status "new"
XADD orders * customer "Diana" product "Thingamajig" quantity "2" status "new"
XADD orders * customer "Eve" product "Whatchamacallit" quantity "7" status "new"

# View all messages
XRANGE orders - +

# Check stream length
XLEN orders
```

**Expected output:**
```
(integer) 5
```

### Step 2.2: Create a Consumer Group

```bash
# Create consumer group starting from the beginning of the stream
XGROUP CREATE orders order-processors 0

# View group info
XINFO GROUPS orders
```

**Expected output:**
```
1) 1) "name"
   2) "order-processors"
   3) "consumers"
   4) (integer) 0
   5) "pending"
   6) (integer) 0
   7) "last-delivered-id"
   8) "0-0"
```

### Step 2.3: Read Messages as Consumers

In **Terminal 1** (consumer-1):

```bash
# Read 2 messages as consumer-1
XREADGROUP GROUP order-processors consumer-1 COUNT 2 STREAMS orders >
```

In **Terminal 2** (consumer-2):

```bash
# Read 2 messages as consumer-2
XREADGROUP GROUP order-processors consumer-2 COUNT 2 STREAMS orders >
```

**Expected behavior:** Each consumer gets different messages (load balanced within the group).

### Step 2.4: Check Pending Messages

```bash
# View pending messages summary
XPENDING orders order-processors

# View detailed pending messages
XPENDING orders order-processors - + 10
```

**Expected output:**
```
1) (integer) 4
2) "1700000000000-0"
3) "1700000000003-0"
4) 1) 1) "consumer-1"
      2) "2"
   2) 1) "consumer-2"
      2) "2"
```

### Step 2.5: Acknowledge Messages

```bash
# Acknowledge consumer-1's messages (use actual IDs from your output)
XACK orders order-processors <message-id-1> <message-id-2>

# Check pending again
XPENDING orders order-processors
```

**Expected output (consumer-1's messages acknowledged):**
```
1) (integer) 2
...
4) 1) 1) "consumer-2"
      2) "2"
```

### Step 2.6: Read Remaining Messages

```bash
# consumer-1 reads the remaining message
XREADGROUP GROUP order-processors consumer-1 COUNT 10 STREAMS orders >

# Acknowledge it
XACK orders order-processors <message-id>
```

---

## Lab 3: C# Streams Application

### Objective

Build a C# application that produces messages and consumes them with a consumer group.

### Step 3.1: Create the .NET Project

```bash
mkdir -p /tmp/redis-messaging && cd /tmp/redis-messaging
dotnet new console -n RedisMessaging
cd RedisMessaging
dotnet add package StackExchange.Redis
```

### Step 3.2: Write the Application

Replace `Program.cs`:

```csharp
using StackExchange.Redis;

string connectionString = $"{Environment.GetEnvironmentVariable("REDIS_HOST")}:6380," +
    $"password={Environment.GetEnvironmentVariable("REDIS_KEY")}," +
    "ssl=True,abortConnect=False";

var redis = ConnectionMultiplexer.Connect(connectionString);
IDatabase db = redis.GetDatabase();

const string streamKey = "demo:orders";
const string groupName = "processors";
string consumerName = $"consumer-{Environment.ProcessId}";

// === Setup ===
Console.WriteLine("=== Stream Messaging Demo ===\n");

// Create consumer group (ignore if exists)
try { await db.StreamCreateConsumerGroupAsync(streamKey, groupName, "$", createStream: true); }
catch (RedisServerException ex) when (ex.Message.Contains("BUSYGROUP")) { }

// === Produce messages ===
Console.WriteLine("--- Producing Messages ---");
string[] customers = { "Alice", "Bob", "Charlie", "Diana", "Eve" };
for (int i = 0; i < 5; i++)
{
    var id = await db.StreamAddAsync(streamKey, new NameValueEntry[]
    {
        new("customer", customers[i]),
        new("product", $"Product-{i + 1}"),
        new("amount", (i + 1) * 10.99),
    });
    Console.WriteLine($"  Produced: {id}");
}

// === Consume messages ===
Console.WriteLine($"\n--- Consuming as {consumerName} ---");
var entries = await db.StreamReadGroupAsync(streamKey, groupName, consumerName, ">", count: 10);

foreach (var entry in entries)
{
    var fields = entry.Values.ToDictionary(v => v.Name.ToString(), v => v.Value.ToString());
    Console.WriteLine($"  Processing: {entry.Id} — {fields["customer"]} ordered {fields["product"]} (${fields["amount"]})");

    // Acknowledge
    await db.StreamAcknowledgeAsync(streamKey, groupName, entry.Id);
    Console.WriteLine($"    Acknowledged: {entry.Id}");
}

// === Check pending ===
Console.WriteLine("\n--- Pending Messages ---");
var pending = await db.StreamPendingAsync(streamKey, groupName);
Console.WriteLine($"  Total pending: {pending.PendingMessageCount}");

// === Stream info ===
long length = await db.StreamLengthAsync(streamKey);
Console.WriteLine($"\n--- Stream Info ---");
Console.WriteLine($"  Stream length: {length}");

// === Cleanup ===
await db.KeyDeleteAsync(streamKey);
Console.WriteLine("\nCleanup complete.");
redis.Dispose();
```

### Step 3.3: Run the Application

```bash
export REDIS_HOST="ai200redis12345.redis.cache.windows.net"
export REDIS_KEY="your-access-key"
dotnet run
```

**Expected output:**
```
=== Stream Messaging Demo ===

--- Producing Messages ---
  Produced: 1700000000000-0
  Produced: 1700000000001-0
  Produced: 1700000000002-0
  Produced: 1700000000003-0
  Produced: 1700000000004-0

--- Consuming as consumer-12345 ---
  Processing: 1700000000000-0 — Alice ordered Product-1 ($10.99)
    Acknowledged: 1700000000000-0
  Processing: 1700000000001-0 — Bob ordered Product-2 ($21.98)
    Acknowledged: 1700000000001-0
  ...

--- Pending Messages ---
  Total pending: 0

--- Stream Info ---
  Stream length: 5

Cleanup complete.
```

---

## Cleanup

```bash
rm -rf /tmp/redis-messaging
# If done with all Redis labs:
# az group delete --name ai200-redis-lab --yes --no-wait
```

---

## Lab Summary

| Lab | Key Skills Practiced |
|-----|---------------------|
| Lab 1 | Pub/sub subscribe, publish, pattern matching |
| Lab 2 | Stream creation, consumer groups, XREADGROUP, XACK, XPENDING |
| Lab 3 | C# StackExchange.Redis stream producer, consumer, acknowledgment |
```

### Step 5.6 — Create `04-azure-managed-redis/02-redis-event-messaging/code-examples/RedisMessaging.cs`

- [ ] Create `04-azure-managed-redis/02-redis-event-messaging/code-examples/RedisMessaging.cs`

```csharp
// =============================================================================
// Redis Event Messaging - C# StackExchange.Redis Examples
// NuGet packages required:
//   - StackExchange.Redis
// =============================================================================

using StackExchange.Redis;

namespace RedisMessagingExamples;

// =============================================================================
// Example 1: Pub/Sub Publisher and Subscriber
// =============================================================================
public class PubSubExample
{
    private readonly ConnectionMultiplexer _redis;

    public PubSubExample(ConnectionMultiplexer redis) => _redis = redis;

    public async Task SubscribeAsync(string channel)
    {
        ISubscriber sub = _redis.GetSubscriber();

        // Subscribe to a specific channel
        await sub.SubscribeAsync(RedisChannel.Literal(channel), (ch, message) =>
        {
            Console.WriteLine($"[{ch}] Received: {message}");
        });

        Console.WriteLine($"Subscribed to '{channel}'");
    }

    public async Task SubscribePatternAsync(string pattern)
    {
        ISubscriber sub = _redis.GetSubscriber();

        // Subscribe to a pattern (glob-style)
        await sub.SubscribeAsync(RedisChannel.Pattern(pattern), (ch, message) =>
        {
            Console.WriteLine($"[{ch}] (pattern: {pattern}) Received: {message}");
        });

        Console.WriteLine($"Subscribed to pattern '{pattern}'");
    }

    public async Task PublishAsync(string channel, string message)
    {
        ISubscriber sub = _redis.GetSubscriber();
        long receivers = await sub.PublishAsync(
            RedisChannel.Literal(channel), message);
        Console.WriteLine($"Published to '{channel}' — {receivers} receiver(s)");
    }

    public async Task UnsubscribeAsync(string channel)
    {
        ISubscriber sub = _redis.GetSubscriber();
        await sub.UnsubscribeAsync(RedisChannel.Literal(channel));
        Console.WriteLine($"Unsubscribed from '{channel}'");
    }
}

// =============================================================================
// Example 2: Stream Producer
// =============================================================================
public class StreamProducer
{
    private readonly IDatabase _db;

    public StreamProducer(IDatabase db) => _db = db;

    public async Task<RedisValue> ProduceAsync(
        string stream, Dictionary<string, string> fields)
    {
        var entries = fields.Select(
            kv => new NameValueEntry(kv.Key, kv.Value)).ToArray();

        var messageId = await _db.StreamAddAsync(stream, entries);
        Console.WriteLine($"Produced message {messageId} to '{stream}'");
        return messageId;
    }

    public async Task ProduceBatchAsync(
        string stream, IEnumerable<Dictionary<string, string>> messages,
        int maxLength = 10000)
    {
        foreach (var fields in messages)
        {
            var entries = fields.Select(
                kv => new NameValueEntry(kv.Key, kv.Value)).ToArray();

            await _db.StreamAddAsync(stream, entries,
                maxLength: maxLength, useApproximateMaxLength: true);
        }
    }
}

// =============================================================================
// Example 3: Stream Consumer with Consumer Group
// =============================================================================
public class StreamConsumer
{
    private readonly IDatabase _db;
    private readonly string _stream;
    private readonly string _group;
    private readonly string _consumer;

    public StreamConsumer(
        IDatabase db, string stream, string group, string consumer)
    {
        _db = db;
        _stream = stream;
        _group = group;
        _consumer = consumer;
    }

    public async Task InitializeGroupAsync(string startId = "$")
    {
        try
        {
            await _db.StreamCreateConsumerGroupAsync(
                _stream, _group, startId, createStream: true);
            Console.WriteLine($"Created consumer group '{_group}' on '{_stream}'");
        }
        catch (RedisServerException ex) when (ex.Message.Contains("BUSYGROUP"))
        {
            Console.WriteLine($"Consumer group '{_group}' already exists");
        }
    }

    public async Task ConsumeAsync(
        Func<StreamEntry, Task<bool>> handler,
        int batchSize = 10,
        CancellationToken ct = default)
    {
        Console.WriteLine($"Consumer '{_consumer}' starting on group '{_group}'...");

        while (!ct.IsCancellationRequested)
        {
            var entries = await _db.StreamReadGroupAsync(
                _stream, _group, _consumer, ">", count: batchSize);

            if (entries.Length == 0)
            {
                await Task.Delay(500, ct);
                continue;
            }

            foreach (var entry in entries)
            {
                try
                {
                    bool success = await handler(entry);
                    if (success)
                    {
                        await _db.StreamAcknowledgeAsync(
                            _stream, _group, entry.Id);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine(
                        $"Error processing {entry.Id}: {ex.Message}");
                    // Message stays in PEL for retry
                }
            }
        }
    }
}

// =============================================================================
// Example 4: Pending Message Recovery (Dead-Letter Handler)
// =============================================================================
public class PendingMessageRecovery
{
    private readonly IDatabase _db;
    private readonly string _stream;
    private readonly string _group;
    private readonly string _consumer;
    private readonly int _maxRetries;
    private readonly string _deadLetterStream;

    public PendingMessageRecovery(
        IDatabase db, string stream, string group, string consumer,
        int maxRetries = 3, string? deadLetterStream = null)
    {
        _db = db;
        _stream = stream;
        _group = group;
        _consumer = consumer;
        _maxRetries = maxRetries;
        _deadLetterStream = deadLetterStream ?? $"{stream}:dead-letters";
    }

    public async Task RecoverPendingMessagesAsync(long minIdleTimeMs = 60000)
    {
        // Get pending messages
        var pending = await _db.StreamPendingMessagesAsync(
            _stream, _group, 100, RedisValue.Null);

        foreach (var msg in pending)
        {
            if (msg.IdleTimeInMilliseconds < minIdleTimeMs)
                continue;

            if (msg.DeliveryCount > _maxRetries)
            {
                // Dead-letter: move to DLQ and acknowledge
                await MoveToDeadLetterAsync(msg.MessageId, msg.DeliveryCount);
                await _db.StreamAcknowledgeAsync(
                    _stream, _group, msg.MessageId);
                Console.WriteLine(
                    $"Dead-lettered: {msg.MessageId} (deliveries: {msg.DeliveryCount})");
            }
            else
            {
                // Claim and retry
                var claimed = await _db.StreamClaimAsync(
                    _stream, _group, _consumer,
                    (long)minIdleTimeMs,
                    new RedisValue[] { msg.MessageId });

                if (claimed.Length > 0)
                {
                    Console.WriteLine(
                        $"Claimed: {msg.MessageId} (delivery #{msg.DeliveryCount + 1})");
                }
            }
        }
    }

    private async Task MoveToDeadLetterAsync(
        RedisValue messageId, long deliveryCount)
    {
        // Read the original message
        var messages = await _db.StreamRangeAsync(
            _stream, messageId, messageId, count: 1);

        if (messages.Length > 0)
        {
            var fields = new List<NameValueEntry>
            {
                new("original-stream", _stream),
                new("original-id", messageId.ToString()),
                new("delivery-count", deliveryCount.ToString()),
                new("dead-lettered-at", DateTimeOffset.UtcNow.ToString("O")),
            };

            // Copy original fields
            foreach (var nv in messages[0].Values)
                fields.Add(new NameValueEntry($"original-{nv.Name}", nv.Value));

            await _db.StreamAddAsync(_deadLetterStream, fields.ToArray());
        }
    }
}

// =============================================================================
// Example 5: Cache Invalidation via Pub/Sub
// =============================================================================
public class CacheInvalidationExample
{
    private readonly ConnectionMultiplexer _redis;

    public CacheInvalidationExample(ConnectionMultiplexer redis) =>
        _redis = redis;

    public async Task StartListeningForInvalidationsAsync()
    {
        ISubscriber sub = _redis.GetSubscriber();

        await sub.SubscribeAsync(
            RedisChannel.Pattern("cache:invalidate:*"), (channel, key) =>
            {
                Console.WriteLine($"Invalidating local cache for: {key}");
                // Remove from local in-memory cache (e.g., MemoryCache)
                // _memoryCache.Remove(key.ToString());
            });

        Console.WriteLine("Listening for cache invalidation events...");
    }

    public async Task InvalidateCacheAsync(string key)
    {
        IDatabase db = _redis.GetDatabase();
        ISubscriber sub = _redis.GetSubscriber();

        // Delete from Redis
        await db.KeyDeleteAsync(key);

        // Notify all instances to clear local cache
        await sub.PublishAsync(
            RedisChannel.Literal($"cache:invalidate:{key}"), key);

        Console.WriteLine($"Cache invalidated and broadcast for: {key}");
    }
}
```

### Step 5.7 — Commit Redis Event Messaging

- [ ] Stage and commit all files in `04-azure-managed-redis/02-redis-event-messaging/`:

```bash
git add 04-azure-managed-redis/02-redis-event-messaging/
git commit -m "Add Redis Event Messaging study content (AI-200 Chunk 3)

Complete 5-file treatment covering Redis pub/sub, Redis Streams, consumer
groups, message acknowledgment, dead-letter handling, and StackExchange.Redis
subscriber patterns."
```

---

## Task Block 6: Redis Vector Storage (Python)

### Step 6.1 — Write `04-azure-managed-redis/03-redis-vector-storage/README.md`

- [ ] Replace the placeholder README at `04-azure-managed-redis/03-redis-vector-storage/README.md`

```markdown
# Redis Vector Storage

## Learning Path 4: Azure Managed Redis

### Overview

This module covers Redis as a vector database using the RediSearch module for vector similarity search. You must understand HNSW and FLAT index types in Redis, how to create vector indexes, perform similarity queries with hybrid filtering, and integrate with Python using redis-py.

### Learning Objectives

After completing this module, you should be able to:

- Configure Redis Enterprise for vector search with RediSearch
- Create FLAT and HNSW vector indexes
- Store embeddings as Redis hashes with vector fields
- Perform KNN and range-based similarity queries
- Combine vector search with tag, numeric, and text filters
- Use redis-py for vector operations in Python

### Exam Relevance

This topic falls under **"Implement vector search solutions"** within the AI-200 data tier. Expect 2-3 questions covering:

- Redis Enterprise tier requirement for RediSearch
- FLAT vs HNSW index type selection
- Vector query syntax (`KNN`, `VECTOR_RANGE`)
- Hybrid filtering with vector search
- Comparison with pgvector for vector storage

### Microsoft Learn Resources

| Resource | Link |
|----------|------|
| Vector search in Azure Cache for Redis | https://learn.microsoft.com/en-us/azure/azure-cache-for-redis/cache-tutorial-vector-similarity |
| RediSearch vector similarity | https://redis.io/docs/interact/search-and-query/search/vectors/ |
| redis-py vector search | https://redis.readthedocs.io/en/stable/examples/search_vector_similarity_examples.html |

### Study Materials in This Module

| File | Description |
|------|-------------|
| [notes.md](notes.md) | Comprehensive study notes for Redis vector storage |
| [cheat-sheet.md](cheat-sheet.md) | Index creation, query syntax, filter patterns |
| [practice-questions.md](practice-questions.md) | 10 exam-style practice questions with explanations |
| [hands-on-lab.md](hands-on-lab.md) | Step-by-step labs: create indexes, store/query vectors |
| [code-examples/](code-examples/) | Python redis-py vector search examples |
```

### Step 6.2 — Write `04-azure-managed-redis/03-redis-vector-storage/notes.md`

- [ ] Create `04-azure-managed-redis/03-redis-vector-storage/notes.md`

```markdown
# Redis Vector Storage - Study Notes

## 1. Redis as a Vector Database

### Why Redis for Vectors?

Redis with the RediSearch module provides sub-millisecond vector similarity search with the ability to combine vector queries with attribute filtering. It excels as a real-time vector cache or primary vector store for low-latency requirements.

### Key Advantages

| Advantage | Description |
|-----------|-------------|
| **Sub-millisecond latency** | In-memory storage for fastest possible vector queries |
| **Hybrid queries** | Combine vector similarity with tag, numeric, and text filters |
| **Real-time updates** | Vectors are searchable immediately after insertion |
| **Familiar Redis operations** | Use standard Redis hash operations to store and update vectors |
| **Horizontal scaling** | Redis clustering distributes vectors across shards |

### Requirements

| Requirement | Details |
|-------------|---------|
| **Redis tier** | Enterprise or Enterprise Flash (RediSearch module required) |
| **Module** | RediSearch 2.4+ |
| **Maximum dimensions** | 32,768 |
| **Vector types** | FLOAT32, FLOAT64 |

**Exam tip:** Vector search requires the Enterprise or Enterprise Flash tier of Azure Cache for Redis. Basic, Standard, and Premium tiers do NOT include the RediSearch module. This is a key tier distinction for exam questions.

---

## 2. Index Types

### FLAT Index

FLAT performs an exact brute-force search by computing the distance between the query vector and every indexed vector.

| Characteristic | Value |
|---------------|-------|
| **Recall** | 100% (exact) |
| **Speed** | O(n) — linear with dataset size |
| **Memory** | Low (no additional graph structure) |
| **Best for** | Small datasets (< 100K vectors), accuracy-critical use cases |
| **Build time** | Instant (no training) |

### HNSW Index

HNSW (Hierarchical Navigable Small World) performs approximate nearest neighbor search using a multi-layer graph.

| Characteristic | Value |
|---------------|-------|
| **Recall** | ~95-99% (configurable) |
| **Speed** | O(log n) — logarithmic with dataset size |
| **Memory** | Higher (graph structure) |
| **Best for** | Large datasets (> 100K vectors), latency-sensitive use cases |
| **Build time** | Longer (graph construction) |

### FLAT vs HNSW Decision

| Question | FLAT | HNSW |
|----------|------|------|
| Dataset < 100K vectors? | Preferred | Works |
| Need 100% recall? | Yes | No (approximate) |
| Need sub-millisecond at scale? | No | Yes |
| Memory constrained? | Preferred | Higher usage |
| Frequent inserts? | Fast | Moderate |

**Exam tip:** FLAT is the only option when exact (100%) recall is required. HNSW is the default choice for production workloads with large datasets because it provides logarithmic query time.

---

## 3. Creating Vector Indexes

### Index Creation with FT.CREATE

```bash
# Create an HNSW index on hash documents
FT.CREATE idx:documents
  ON HASH PREFIX 1 doc:
  SCHEMA
    title TEXT WEIGHT 1.0
    content TEXT WEIGHT 1.0
    category TAG SEPARATOR ","
    created_at NUMERIC SORTABLE
    embedding VECTOR HNSW 6
      TYPE FLOAT32
      DIM 1536
      DISTANCE_METRIC COSINE
```

### Index Parameters

#### HNSW Parameters

| Parameter | Description | Default | Range |
|-----------|-------------|---------|-------|
| `TYPE` | Vector element type | FLOAT32 | FLOAT32, FLOAT64 |
| `DIM` | Number of dimensions | Required | 1-32768 |
| `DISTANCE_METRIC` | Distance function | Required | COSINE, L2, IP |
| `M` | Max connections per node | 16 | 2-4096 |
| `EF_CONSTRUCTION` | Construction search depth | 200 | 1-4096 |
| `EF_RUNTIME` | Query search depth | 10 | 1-4096 |

#### FLAT Parameters

| Parameter | Description | Default |
|-----------|-------------|---------|
| `TYPE` | Vector element type | FLOAT32 |
| `DIM` | Number of dimensions | Required |
| `DISTANCE_METRIC` | Distance function | Required |
| `BLOCK_SIZE` | Block size for memory allocation | 1024 |

### Distance Metrics

| Metric | Description | Range | Most Similar |
|--------|-------------|-------|------------|
| **COSINE** | 1 - cosine similarity | 0 to 2 | 0 |
| **L2** | Euclidean distance | 0 to inf | 0 |
| **IP** | Inner product (negated) | -inf to inf | Most negative |

**Exam tip:** Redis's COSINE metric returns cosine distance (1 - cosine similarity), not cosine similarity directly. A result of 0 means identical vectors. This is the same convention as pgvector's `<=>` operator.

---

## 4. Storing Vectors

Vectors are stored in Redis hashes alongside other fields:

```bash
# Store a document with an embedding
HSET doc:1
  title "Azure AI Search"
  content "Cloud search with built-in AI"
  category "search"
  created_at 1700000000
  embedding "\x00\x00\x80?\x00\x00\x00@..."  # binary float32 data
```

In Python with redis-py:

```python
import numpy as np
import redis

r = redis.Redis(host="myredis.redis.cache.windows.net", port=6380,
                password="key", ssl=True)

# Store a vector as bytes
embedding = np.array([0.1, 0.2, 0.3, ...], dtype=np.float32)
r.hset("doc:1", mapping={
    "title": "Azure AI Search",
    "content": "Cloud search with built-in AI",
    "category": "search",
    "created_at": 1700000000,
    "embedding": embedding.tobytes(),
})
```

**Exam tip:** Redis stores vectors as raw bytes (FLOAT32 or FLOAT64), not as string representations. Use `numpy.tobytes()` in Python or `BitConverter.GetBytes()` in C# to convert vectors to the correct binary format.

---

## 5. Vector Search Queries

### KNN (K-Nearest Neighbors) Query

```bash
# Find the 5 most similar documents
FT.SEARCH idx:documents
  "*=>[KNN 5 @embedding $query_vec AS distance]"
  PARAMS 2 query_vec "\x00\x00\x80?..."
  SORTBY distance
  RETURN 3 title category distance
  DIALECT 2
```

### KNN with Pre-Filter

```bash
# Find top 5 similar documents in category "database"
FT.SEARCH idx:documents
  "(@category:{database})=>[KNN 5 @embedding $query_vec AS distance]"
  PARAMS 2 query_vec "\x00\x00\x80?..."
  SORTBY distance
  RETURN 3 title category distance
  DIALECT 2
```

### Range Query

```bash
# Find all documents within cosine distance 0.3
FT.SEARCH idx:documents
  "@embedding:[VECTOR_RANGE 0.3 $query_vec]"
  PARAMS 2 query_vec "\x00\x00\x80?..."
  RETURN 3 title category __embedding_score
  SORTBY __embedding_score
  DIALECT 2
```

### Hybrid Filter Patterns

```bash
# Vector + tag filter
"(@category:{ai|database})=>[KNN 10 @embedding $vec AS dist]"

# Vector + numeric range
"(@created_at:[1700000000 +inf])=>[KNN 10 @embedding $vec AS dist]"

# Vector + text search
"(@content:vector search)=>[KNN 10 @embedding $vec AS dist]"

# Combined filters
"(@category:{ai} @created_at:[1700000000 +inf])=>[KNN 5 @embedding $vec AS dist]"
```

**Exam tip:** Redis vector queries use a pre-filter pattern: the filter expression comes before `=>[KNN ...]`. The filter reduces the candidate set before the vector search runs, improving performance. Use `*` as the filter to search all documents.

---

## 6. Python redis-py Integration

### Setting Up

```python
# pip install redis numpy openai

import redis
import numpy as np
from redis.commands.search.field import (
    TextField, TagField, NumericField, VectorField
)
from redis.commands.search.indexDefinition import IndexDefinition, IndexType
from redis.commands.search.query import Query
```

### Creating an Index

```python
r = redis.Redis(host="...", port=6380, password="...", ssl=True)

# Define the schema
schema = (
    TextField("title", weight=1.0),
    TextField("content", weight=1.0),
    TagField("category", separator=","),
    NumericField("created_at", sortable=True),
    VectorField("embedding",
        "HNSW", {
            "TYPE": "FLOAT32",
            "DIM": 1536,
            "DISTANCE_METRIC": "COSINE",
            "M": 16,
            "EF_CONSTRUCTION": 200,
        }),
)

definition = IndexDefinition(prefix=["doc:"], index_type=IndexType.HASH)

# Create the index (drop if exists)
try:
    r.ft("idx:documents").dropindex(delete_documents=False)
except:
    pass
r.ft("idx:documents").create_index(schema, definition=definition)
```

### Storing Documents with Vectors

```python
from openai import AzureOpenAI

client = AzureOpenAI(azure_endpoint="...", api_key="...", api_version="2024-02-01")

def get_embedding(text: str) -> np.ndarray:
    response = client.embeddings.create(input=text, model="text-embedding-3-small")
    return np.array(response.data[0].embedding, dtype=np.float32)

# Store documents
documents = [
    {"title": "pgvector", "content": "PostgreSQL vector extension", "category": "database"},
    {"title": "Redis Search", "content": "Redis vector similarity", "category": "database"},
    {"title": "Azure AI", "content": "AI services on Azure", "category": "ai"},
]

pipe = r.pipeline()
for i, doc in enumerate(documents):
    embedding = get_embedding(doc["content"])
    pipe.hset(f"doc:{i}", mapping={
        **doc,
        "created_at": int(time.time()),
        "embedding": embedding.tobytes(),
    })
pipe.execute()
```

### KNN Search

```python
query_text = "vector database for AI"
query_emb = get_embedding(query_text)

q = (
    Query("*=>[KNN 5 @embedding $vec AS distance]")
    .sort_by("distance")
    .return_fields("title", "category", "distance")
    .dialect(2)
)

results = r.ft("idx:documents").search(
    q, query_params={"vec": query_emb.tobytes()})

for doc in results.docs:
    print(f"  {doc.title} [{doc.category}] — distance: {doc.distance}")
```

### Filtered Search

```python
# Filter by category
q = (
    Query("(@category:{database})=>[KNN 5 @embedding $vec AS distance]")
    .sort_by("distance")
    .return_fields("title", "category", "distance")
    .dialect(2)
)

results = r.ft("idx:documents").search(
    q, query_params={"vec": query_emb.tobytes()})
```

---

## 7. Redis vs pgvector Comparison

| Feature | Redis (RediSearch) | pgvector |
|---------|-------------------|----------|
| **Latency** | Sub-millisecond | Low milliseconds |
| **Storage** | In-memory | On-disk (with caching) |
| **Max dimensions** | 32,768 | 2,000 |
| **Index types** | FLAT, HNSW | IVFFlat, HNSW |
| **Filtering** | Tag, numeric, text + vector | Full SQL WHERE + vector |
| **Transactions** | Limited | Full ACID |
| **Cost** | Higher (memory-bound) | Lower (disk-based) |
| **Best for** | Real-time cache, low-latency queries | Unified data + vector store |
| **Tier requirement** | Enterprise/Enterprise Flash | Any Flexible Server tier |

**Exam tip:** Choose Redis for sub-millisecond latency requirements and real-time vector caching. Choose pgvector when you need vectors alongside relational data in a transactional store. They can be used together — pgvector as the persistent store, Redis as the vector cache.
```

### Step 6.3 — Write `04-azure-managed-redis/03-redis-vector-storage/cheat-sheet.md`

- [ ] Create `04-azure-managed-redis/03-redis-vector-storage/cheat-sheet.md`

```markdown
# Cheat Sheet - Redis Vector Storage

## Index Creation

```bash
# HNSW index (approximate, fast queries)
FT.CREATE idx:docs ON HASH PREFIX 1 doc:
  SCHEMA
    title TEXT
    category TAG
    created_at NUMERIC SORTABLE
    embedding VECTOR HNSW 6
      TYPE FLOAT32 DIM 1536 DISTANCE_METRIC COSINE

# FLAT index (exact, brute-force)
FT.CREATE idx:docs_flat ON HASH PREFIX 1 doc:
  SCHEMA
    title TEXT
    embedding VECTOR FLAT 6
      TYPE FLOAT32 DIM 1536 DISTANCE_METRIC COSINE

# HNSW with custom params
FT.CREATE idx:docs_tuned ON HASH PREFIX 1 doc:
  SCHEMA
    embedding VECTOR HNSW 12
      TYPE FLOAT32 DIM 1536 DISTANCE_METRIC COSINE
      M 24 EF_CONSTRUCTION 200 EF_RUNTIME 100

# Drop index (keep documents)
FT.DROPINDEX idx:docs

# Index info
FT.INFO idx:docs
```

## Storing Vectors

```bash
# Store as hash with binary vector data
HSET doc:1 title "Doc Title" category "ai" embedding "\x00\x00..."
```

```python
# Python: store with numpy
import numpy as np
embedding = np.array([0.1, 0.2, ...], dtype=np.float32)
r.hset("doc:1", mapping={
    "title": "Doc Title",
    "category": "ai",
    "embedding": embedding.tobytes(),
})
```

## Query Syntax

### KNN Queries

```bash
# Basic KNN (all docs)
FT.SEARCH idx:docs "*=>[KNN 5 @embedding $vec AS dist]"
  PARAMS 2 vec "\x00..." SORTBY dist DIALECT 2

# KNN with tag filter
FT.SEARCH idx:docs "(@category:{ai})=>[KNN 5 @embedding $vec AS dist]"
  PARAMS 2 vec "\x00..." SORTBY dist DIALECT 2

# KNN with numeric filter
FT.SEARCH idx:docs "(@created_at:[1700000000 +inf])=>[KNN 5 @embedding $vec AS dist]"
  PARAMS 2 vec "\x00..." SORTBY dist DIALECT 2

# KNN with text filter
FT.SEARCH idx:docs "(@title:vector search)=>[KNN 5 @embedding $vec AS dist]"
  PARAMS 2 vec "\x00..." SORTBY dist DIALECT 2

# Combined filters
FT.SEARCH idx:docs "(@category:{ai} @created_at:[1700000000 +inf])=>[KNN 10 @embedding $vec AS dist]"
  PARAMS 2 vec "\x00..." SORTBY dist DIALECT 2
```

### Range Queries

```bash
# All docs within distance 0.3
FT.SEARCH idx:docs "@embedding:[VECTOR_RANGE 0.3 $vec]"
  PARAMS 2 vec "\x00..." SORTBY __embedding_score DIALECT 2
```

## Python redis-py Snippets

```python
# pip install redis numpy

import redis
import numpy as np
from redis.commands.search.field import TextField, TagField, NumericField, VectorField
from redis.commands.search.indexDefinition import IndexDefinition, IndexType
from redis.commands.search.query import Query

# Connect
r = redis.Redis(host="...", port=6380, password="...", ssl=True)

# Create index
schema = (
    TextField("title"),
    TagField("category"),
    NumericField("created_at", sortable=True),
    VectorField("embedding", "HNSW", {
        "TYPE": "FLOAT32", "DIM": 1536, "DISTANCE_METRIC": "COSINE"
    }),
)
defn = IndexDefinition(prefix=["doc:"], index_type=IndexType.HASH)
r.ft("idx").create_index(schema, definition=defn)

# Store
emb = np.random.rand(1536).astype(np.float32)
r.hset("doc:1", mapping={"title": "Test", "category": "ai", "embedding": emb.tobytes()})

# KNN search
q = (Query("*=>[KNN 5 @embedding $vec AS dist]")
     .sort_by("dist").return_fields("title", "dist").dialect(2))
results = r.ft("idx").search(q, query_params={"vec": emb.tobytes()})

# Filtered search
q = (Query("(@category:{ai})=>[KNN 5 @embedding $vec AS dist]")
     .sort_by("dist").return_fields("title", "dist").dialect(2))
results = r.ft("idx").search(q, query_params={"vec": emb.tobytes()})

# Range search
q = (Query("@embedding:[VECTOR_RANGE 0.3 $vec]")
     .sort_by("__embedding_score").return_fields("title").dialect(2))
results = r.ft("idx").search(q, query_params={"vec": emb.tobytes()})
```

---

## FLAT vs HNSW Quick Reference

| | FLAT | HNSW |
|--|------|------|
| Recall | 100% | ~95-99% |
| Speed | O(n) | O(log n) |
| Memory | Low | Higher |
| Best for | < 100K vectors | > 100K vectors |
| Exact results? | Yes | No (approximate) |

## Distance Metrics

| Metric | Range | Most Similar | Use Case |
|--------|-------|-------------|----------|
| COSINE | 0-2 | 0 | Text embeddings |
| L2 | 0-inf | 0 | Image embeddings |
| IP | -inf to inf | Most negative | Normalized vectors |

---

## Common Exam Gotchas

1. **Enterprise tier required** for RediSearch and vector search. Premium does NOT support it.
2. **Vectors are stored as raw bytes** (FLOAT32), not JSON arrays or strings.
3. **COSINE returns distance (0-2)**, not similarity (0-1). Lower = more similar.
4. **Pre-filter syntax**: filter BEFORE `=>[KNN ...]`, not after.
5. **`*` matches all documents** — use as the filter for unfiltered KNN.
6. **DIALECT 2 is required** for vector search queries.
7. **FLAT gives 100% recall** but is O(n). HNSW is approximate but O(log n).
8. **Max dimensions is 32,768** in Redis, vs 2,000 in pgvector.
9. **Vectors are immediately searchable** after insertion — no index rebuild needed.
10. **EF_RUNTIME controls query recall** (higher = better recall, slower query).
```

### Step 6.4 — Write `04-azure-managed-redis/03-redis-vector-storage/practice-questions.md`

- [ ] Create `04-azure-managed-redis/03-redis-vector-storage/practice-questions.md`

```markdown
# Practice Questions - Redis Vector Storage

## Question 1 - Tier Requirement

You want to use Redis as a vector database for similarity search in your Azure application. Which Azure Cache for Redis tier must you use?

- A) Standard
- B) Premium
- C) Enterprise or Enterprise Flash
- D) Any tier with the vector module enabled

<details>
<summary>Answer</summary>

**C) Enterprise or Enterprise Flash**

Vector search in Redis requires the RediSearch module, which is only available in the Enterprise and Enterprise Flash tiers. Standard and Premium tiers do not include RediSearch. There is no way to enable the vector module on lower tiers.

</details>

---

## Question 2 - Index Type Selection

Your application stores 50,000 product embeddings and requires 100% accurate similarity search results for compliance reasons. Which Redis vector index type should you use?

- A) HNSW
- B) FLAT
- C) IVFFlat
- D) B-tree

<details>
<summary>Answer</summary>

**B) FLAT**

FLAT index performs exact brute-force search, guaranteeing 100% recall. For 50,000 vectors, FLAT is still performant (O(n) with n=50K is manageable). HNSW provides approximate results with less than 100% recall. IVFFlat is a pgvector index type, not available in Redis. B-tree indexes do not support vector similarity search.

</details>

---

## Question 3 - Vector Storage Format

You are storing embeddings in Redis hashes. Your Python code generates a list of 1536 floating-point numbers. How should you store the embedding in the Redis hash?

- A) As a JSON string: `json.dumps(embedding)`
- B) As a comma-separated string: `",".join(str(x) for x in embedding)`
- C) As raw bytes: `np.array(embedding, dtype=np.float32).tobytes()`
- D) As a Python pickle: `pickle.dumps(embedding)`

<details>
<summary>Answer</summary>

**C) As raw bytes: `np.array(embedding, dtype=np.float32).tobytes()`**

Redis RediSearch expects vector data in raw binary format (FLOAT32 or FLOAT64). Converting to a numpy array with dtype=float32 and calling .tobytes() produces the correct binary representation. JSON strings, comma-separated strings, and pickle formats are not recognized by the RediSearch vector index.

</details>

---

## Question 4 - Query Syntax

You want to find the 10 most similar documents to a query vector, but only among documents tagged as "database". Which query pattern is correct?

- A) `"*=>[KNN 10 @embedding $vec AS dist]" WHERE category = "database"`
- B) `"(@category:{database})=>[KNN 10 @embedding $vec AS dist]"`
- C) `"*=>[KNN 10 @embedding $vec AS dist WHERE @category:{database}]"`
- D) `"*=>[KNN 10 @embedding $vec AS dist]" FILTER category database`

<details>
<summary>Answer</summary>

**B) `"(@category:{database})=>[KNN 10 @embedding $vec AS dist]"`**

Redis vector search uses a pre-filter syntax where the filter expression precedes `=>`. Tag filters use the `@field:{value}` syntax. Options A, C, and D use invalid syntax. The filter is applied before the KNN search, reducing the candidate set.

</details>

---

## Question 5 - HNSW Parameters

You increase `EF_RUNTIME` from 10 to 200 on your HNSW index. What is the effect?

- A) The index is rebuilt with more connections
- B) Query recall improves but query latency increases
- C) Index memory usage increases significantly
- D) Insert performance decreases

<details>
<summary>Answer</summary>

**B) Query recall improves but query latency increases**

`EF_RUNTIME` controls the size of the dynamic candidate list during query execution. A larger value explores more candidates, improving recall at the cost of higher latency. It does not affect the index structure (that is controlled by `M` and `EF_CONSTRUCTION`), memory usage, or insert performance. It is a query-time parameter.

</details>

---

## Question 6 - Distance Metric Result

You run a cosine distance vector search and get a result with distance 0.15. What does this value represent?

- A) The cosine similarity is 0.15 (15% similar)
- B) The cosine distance is 0.15 (the cosine similarity is 0.85)
- C) The L2 distance is 0.15
- D) The result is 15% of the maximum distance

<details>
<summary>Answer</summary>

**B) The cosine distance is 0.15 (the cosine similarity is 0.85)**

Redis returns cosine distance, which equals 1 - cosine similarity. A distance of 0.15 means the cosine similarity is 1 - 0.15 = 0.85, indicating high similarity. Lower distance values indicate more similar vectors. A distance of 0 means identical direction.

</details>

---

## Question 7 - Redis vs pgvector

Your application needs vector search with full ACID transactions, complex JOINs between vector results and relational tables, and does not require sub-millisecond latency. Which vector store should you choose?

- A) Redis with RediSearch
- B) PostgreSQL with pgvector
- C) Azure AI Search
- D) Cosmos DB with vector indexing

<details>
<summary>Answer</summary>

**B) PostgreSQL with pgvector**

pgvector provides full ACID transactions, standard SQL JOINs, and keeps vectors alongside relational data. Redis lacks full transaction support and relational capabilities. The question states sub-millisecond latency is not required, which is Redis's primary advantage. Azure AI Search and Cosmos DB would work but add unnecessary complexity when the requirement is relational + vector integration.

</details>

---

## Question 8 - Vector Range Query

You want to find ALL documents within a cosine distance of 0.2 from a query vector, without specifying a fixed number of results. Which query type should you use?

- A) `*=>[KNN 1000 @embedding $vec AS dist]` with a distance filter
- B) `@embedding:[VECTOR_RANGE 0.2 $vec]`
- C) `*=>[KNN * @embedding $vec AS dist]`
- D) Range queries are not supported in Redis vector search

<details>
<summary>Answer</summary>

**B) `@embedding:[VECTOR_RANGE 0.2 $vec]`**

`VECTOR_RANGE` returns all documents within the specified distance threshold, regardless of count. This is different from KNN, which returns a fixed number of results. Option A uses KNN with an arbitrarily high k, which is inefficient. Option C is invalid syntax. Range queries are fully supported in Redis vector search.

</details>

---

## Question 9 - Immediate Searchability

You add a new document with a vector embedding to a Redis hash. When can this vector be found by similarity search queries?

- A) After running `FT.REINDEX`
- B) After the next index refresh cycle (every 30 seconds)
- C) Immediately — the vector is searchable as soon as it is stored
- D) After running `BGSAVE` to persist the data

<details>
<summary>Answer</summary>

**C) Immediately — the vector is searchable as soon as it is stored**

Redis RediSearch indexes documents in real-time. When a hash matching the index prefix is created or updated, the index is updated automatically. There is no reindex command or refresh cycle needed. This is a key advantage of Redis for real-time vector search workloads. BGSAVE is for persistence, not indexing.

</details>

---

## Question 10 - Maximum Dimensions

Your embedding model outputs 3072-dimensional vectors. Can you store and index these in both Redis and pgvector?

- A) Yes in both — Redis supports up to 32,768 and pgvector supports up to 2,000 dimensions
- B) Yes in Redis (32,768 max), but NOT in pgvector (2,000 max) without dimension reduction
- C) Yes in pgvector, but NOT in Redis
- D) Neither supports 3072 dimensions

<details>
<summary>Answer</summary>

**B) Yes in Redis (32,768 max), but NOT in pgvector (2,000 max) without dimension reduction**

Redis supports vectors up to 32,768 dimensions. pgvector has a maximum of 2,000 dimensions. For 3072-dimensional vectors (e.g., text-embedding-3-large at default dimensions), you would need to use reduced dimensions in pgvector (e.g., set `dimensions=1536` in the API call) or use Redis. Alternatively, use text-embedding-3-large with the dimensions parameter to output 2,000 or fewer dimensions.

</details>
```

### Step 6.5 — Write `04-azure-managed-redis/03-redis-vector-storage/hands-on-lab.md`

- [ ] Create `04-azure-managed-redis/03-redis-vector-storage/hands-on-lab.md`

```markdown
# Hands-On Labs - Redis Vector Storage

## Prerequisites

- Azure Cache for Redis Enterprise tier (required for RediSearch)
- Python 3.10+ with pip
- Azure OpenAI resource with a `text-embedding-3-small` deployment

> **Note:** Vector search requires the Enterprise or Enterprise Flash tier. If you only have a Standard/Premium tier from the previous labs, you will need to create an Enterprise instance for this lab.

### Initial Setup

```bash
# Set variables
RESOURCE_GROUP="ai200-redis-lab"
LOCATION="eastus"
REDIS_ENTERPRISE_NAME="ai200redisvec$RANDOM"

# Create Enterprise tier Redis (if not already created)
az redisenterprise create \
  --resource-group $RESOURCE_GROUP \
  --name $REDIS_ENTERPRISE_NAME \
  --location $LOCATION \
  --sku Balanced_B5 \
  --module-name RediSearch

# Get connection details
REDIS_HOST=$(az redisenterprise database show \
  --resource-group $RESOURCE_GROUP \
  --cluster-name $REDIS_ENTERPRISE_NAME \
  --database-name default \
  --query hostName --output tsv)
REDIS_KEY=$(az redisenterprise database list-keys \
  --resource-group $RESOURCE_GROUP \
  --cluster-name $REDIS_ENTERPRISE_NAME \
  --database-name default \
  --query primaryKey --output tsv)

# Install Python packages
pip install redis numpy openai
```

---

## Lab 1: Create a Vector Index

### Objective

Create a Redis vector index and verify it is ready to accept documents.

### Step 1.1: Create the Index

Create a file named `setup_index.py`:

```python
import redis
import os

r = redis.Redis(
    host=os.environ["REDIS_HOST"],
    port=10000,
    password=os.environ["REDIS_KEY"],
    ssl=True,
)

# Test connection
print(f"Connected: {r.ping()}")

# Drop existing index if present
try:
    r.ft("idx:docs").dropindex(delete_documents=False)
    print("Dropped existing index.")
except:
    pass

# Create HNSW vector index
from redis.commands.search.field import TextField, TagField, NumericField, VectorField
from redis.commands.search.indexDefinition import IndexDefinition, IndexType

schema = (
    TextField("title", weight=1.0),
    TextField("content", weight=1.0),
    TagField("category", separator=","),
    NumericField("created_at", sortable=True),
    VectorField("embedding", "HNSW", {
        "TYPE": "FLOAT32",
        "DIM": 1536,
        "DISTANCE_METRIC": "COSINE",
        "M": 16,
        "EF_CONSTRUCTION": 200,
    }),
)

definition = IndexDefinition(prefix=["doc:"], index_type=IndexType.HASH)
r.ft("idx:docs").create_index(schema, definition=definition)
print("Index 'idx:docs' created successfully.")

# Verify
info = r.ft("idx:docs").info()
print(f"Index name: {info['index_name']}")
print(f"Num docs: {info['num_docs']}")
```

Run it:

```bash
export REDIS_HOST="your-enterprise-redis.redis.cache.windows.net"
export REDIS_KEY="your-access-key"
python setup_index.py
```

**Expected output:**
```
Connected: True
Index 'idx:docs' created successfully.
Index name: idx:docs
Num docs: 0
```

---

## Lab 2: Store and Search Vectors

### Objective

Generate embeddings, store them in Redis, and perform similarity searches.

### Step 2.1: Store Documents with Embeddings

Create a file named `store_and_search.py`:

```python
import os
import time
import numpy as np
import redis
from openai import AzureOpenAI
from redis.commands.search.query import Query

# Connections
r = redis.Redis(
    host=os.environ["REDIS_HOST"], port=10000,
    password=os.environ["REDIS_KEY"], ssl=True)

openai_client = AzureOpenAI(
    azure_endpoint=os.environ["AZURE_OPENAI_ENDPOINT"],
    api_key=os.environ["AZURE_OPENAI_API_KEY"],
    api_version="2024-02-01",
)

# Sample documents
documents = [
    {"title": "Azure AI Search", "content": "Cloud search service with built-in AI enrichment capabilities", "category": "search"},
    {"title": "PostgreSQL pgvector", "content": "Open-source extension for vector similarity search in PostgreSQL", "category": "database"},
    {"title": "Azure OpenAI Service", "content": "REST API access to GPT-4 and embedding models on Azure", "category": "ai"},
    {"title": "Redis Vector Search", "content": "In-memory vector similarity search using RediSearch module", "category": "database"},
    {"title": "Cosmos DB", "content": "Globally distributed NoSQL database with vector indexing support", "category": "database"},
    {"title": "Azure Machine Learning", "content": "Cloud service for training and deploying machine learning models", "category": "ai"},
    {"title": "RAG Architecture", "content": "Retrieval-augmented generation combining search with LLM generation", "category": "architecture"},
    {"title": "HNSW Algorithm", "content": "Hierarchical navigable small world graph for approximate nearest neighbor", "category": "algorithm"},
]

# Generate embeddings
print("Generating embeddings...")
texts = [d["content"] for d in documents]
response = openai_client.embeddings.create(input=texts, model="text-embedding-3-small")
embeddings = [np.array(item.embedding, dtype=np.float32) for item in response.data]

# Store in Redis
print("Storing documents...")
pipe = r.pipeline()
for i, doc in enumerate(documents):
    pipe.hset(f"doc:{i}", mapping={
        "title": doc["title"],
        "content": doc["content"],
        "category": doc["category"],
        "created_at": int(time.time()),
        "embedding": embeddings[i].tobytes(),
    })
pipe.execute()
print(f"Stored {len(documents)} documents.")

# === KNN Search ===
print("\n=== KNN Search: 'vector database for AI applications' ===")
query_text = "vector database for AI applications"
query_resp = openai_client.embeddings.create(input=query_text, model="text-embedding-3-small")
query_emb = np.array(query_resp.data[0].embedding, dtype=np.float32)

q = (Query("*=>[KNN 5 @embedding $vec AS distance]")
     .sort_by("distance")
     .return_fields("title", "category", "distance")
     .dialect(2))

results = r.ft("idx:docs").search(q, query_params={"vec": query_emb.tobytes()})
for doc in results.docs:
    print(f"  {doc.title} [{doc.category}] — distance: {doc.distance}")

# === Filtered Search ===
print("\n=== Filtered Search: category 'database' only ===")
q = (Query("(@category:{database})=>[KNN 5 @embedding $vec AS distance]")
     .sort_by("distance")
     .return_fields("title", "category", "distance")
     .dialect(2))

results = r.ft("idx:docs").search(q, query_params={"vec": query_emb.tobytes()})
for doc in results.docs:
    print(f"  {doc.title} [{doc.category}] — distance: {doc.distance}")

# === Range Search ===
print("\n=== Range Search: distance < 0.4 ===")
q = (Query("@embedding:[VECTOR_RANGE 0.4 $vec]")
     .sort_by("__embedding_score")
     .return_fields("title", "__embedding_score")
     .dialect(2))

results = r.ft("idx:docs").search(q, query_params={"vec": query_emb.tobytes()})
print(f"  Found {results.total} documents within range:")
for doc in results.docs:
    print(f"  {doc.title} — score: {doc.__embedding_score}")
```

Run it:

```bash
export AZURE_OPENAI_ENDPOINT="https://your-openai.openai.azure.com/"
export AZURE_OPENAI_API_KEY="your-api-key"
python store_and_search.py
```

**Expected output:**
```
Generating embeddings...
Storing documents...
Stored 8 documents.

=== KNN Search: 'vector database for AI applications' ===
  Redis Vector Search [database] — distance: 0.1456
  PostgreSQL pgvector [database] — distance: 0.1678
  Cosmos DB [database] — distance: 0.1892
  Azure AI Search [search] — distance: 0.2134
  HNSW Algorithm [algorithm] — distance: 0.2367

=== Filtered Search: category 'database' only ===
  Redis Vector Search [database] — distance: 0.1456
  PostgreSQL pgvector [database] — distance: 0.1678
  Cosmos DB [database] — distance: 0.1892

=== Range Search: distance < 0.4 ===
  Found 6 documents within range:
  Redis Vector Search — score: 0.1456
  PostgreSQL pgvector — score: 0.1678
  Cosmos DB — score: 0.1892
  Azure AI Search — score: 0.2134
  HNSW Algorithm — score: 0.2367
  Azure OpenAI Service — score: 0.3456
```

---

## Cleanup

```bash
# Delete the resource group if done with all labs
az group delete --name $RESOURCE_GROUP --yes --no-wait
echo "Cleanup initiated."
```

---

## Lab Summary

| Lab | Key Skills Practiced |
|-----|---------------------|
| Lab 1 | Redis Enterprise index creation, VectorField configuration, index verification |
| Lab 2 | Embedding storage as binary, KNN search, filtered search, range queries |
```

### Step 6.6 — Create `04-azure-managed-redis/03-redis-vector-storage/code-examples/redis_vector_search.py`

- [ ] Create `04-azure-managed-redis/03-redis-vector-storage/code-examples/redis_vector_search.py`

```python
# =============================================================================
# Redis Vector Storage - Python Examples
# pip install: redis numpy openai
# =============================================================================

import os
import time
import numpy as np
import redis
from redis.commands.search.field import (
    TextField, TagField, NumericField, VectorField,
)
from redis.commands.search.indexDefinition import IndexDefinition, IndexType
from redis.commands.search.query import Query
from openai import AzureOpenAI


# =============================================================================
# Example 1: Create Vector Index
# =============================================================================
def create_index(r: redis.Redis, index_name: str = "idx:docs"):
    """Create an HNSW vector index with hybrid search fields."""
    # Drop existing index
    try:
        r.ft(index_name).dropindex(delete_documents=False)
    except Exception:
        pass

    schema = (
        TextField("title", weight=1.0),
        TextField("content", weight=1.0),
        TagField("category", separator=","),
        NumericField("created_at", sortable=True),
        VectorField(
            "embedding",
            "HNSW",
            {
                "TYPE": "FLOAT32",
                "DIM": 1536,
                "DISTANCE_METRIC": "COSINE",
                "M": 16,
                "EF_CONSTRUCTION": 200,
            },
        ),
    )

    definition = IndexDefinition(prefix=["doc:"], index_type=IndexType.HASH)
    r.ft(index_name).create_index(schema, definition=definition)
    print(f"Index '{index_name}' created.")


# =============================================================================
# Example 2: Store Documents with Embeddings
# =============================================================================
def store_documents(
    r: redis.Redis,
    openai_client: AzureOpenAI,
    documents: list[dict],
):
    """Generate embeddings and store documents as Redis hashes."""
    # Batch generate embeddings
    texts = [d["content"] for d in documents]
    response = openai_client.embeddings.create(
        input=texts, model="text-embedding-3-small"
    )
    embeddings = [
        np.array(item.embedding, dtype=np.float32)
        for item in response.data
    ]

    # Store as Redis hashes using pipeline for efficiency
    pipe = r.pipeline()
    for i, doc in enumerate(documents):
        key = f"doc:{i}"
        pipe.hset(
            key,
            mapping={
                "title": doc["title"],
                "content": doc["content"],
                "category": doc.get("category", "general"),
                "created_at": int(time.time()),
                "embedding": embeddings[i].tobytes(),
            },
        )
    pipe.execute()
    print(f"Stored {len(documents)} documents with embeddings.")


# =============================================================================
# Example 3: KNN Vector Search
# =============================================================================
def knn_search(
    r: redis.Redis,
    openai_client: AzureOpenAI,
    query_text: str,
    k: int = 5,
    index_name: str = "idx:docs",
) -> list[dict]:
    """Find the k most similar documents to a query."""
    # Generate query embedding
    response = openai_client.embeddings.create(
        input=query_text, model="text-embedding-3-small"
    )
    query_emb = np.array(response.data[0].embedding, dtype=np.float32)

    # Build and execute query
    q = (
        Query(f"*=>[KNN {k} @embedding $vec AS distance]")
        .sort_by("distance")
        .return_fields("title", "category", "distance")
        .dialect(2)
    )

    results = r.ft(index_name).search(
        q, query_params={"vec": query_emb.tobytes()}
    )

    docs = []
    print(f"\nKNN Search: '{query_text}' (top {k})")
    for doc in results.docs:
        print(f"  {doc.title} [{doc.category}] — distance: {doc.distance}")
        docs.append(
            {"id": doc.id, "title": doc.title, "distance": float(doc.distance)}
        )
    return docs


# =============================================================================
# Example 4: Filtered Vector Search
# =============================================================================
def filtered_search(
    r: redis.Redis,
    openai_client: AzureOpenAI,
    query_text: str,
    category: str,
    k: int = 5,
    index_name: str = "idx:docs",
) -> list[dict]:
    """Vector search filtered by category tag."""
    response = openai_client.embeddings.create(
        input=query_text, model="text-embedding-3-small"
    )
    query_emb = np.array(response.data[0].embedding, dtype=np.float32)

    q = (
        Query(
            f"(@category:{{{category}}})=>[KNN {k} @embedding $vec AS distance]"
        )
        .sort_by("distance")
        .return_fields("title", "category", "distance")
        .dialect(2)
    )

    results = r.ft(index_name).search(
        q, query_params={"vec": query_emb.tobytes()}
    )

    docs = []
    print(f"\nFiltered Search: '{query_text}' in category '{category}'")
    for doc in results.docs:
        print(f"  {doc.title} [{doc.category}] — distance: {doc.distance}")
        docs.append({"id": doc.id, "title": doc.title, "distance": float(doc.distance)})
    return docs


# =============================================================================
# Example 5: Range-Based Vector Search
# =============================================================================
def range_search(
    r: redis.Redis,
    openai_client: AzureOpenAI,
    query_text: str,
    max_distance: float = 0.3,
    index_name: str = "idx:docs",
) -> list[dict]:
    """Find all documents within a distance threshold."""
    response = openai_client.embeddings.create(
        input=query_text, model="text-embedding-3-small"
    )
    query_emb = np.array(response.data[0].embedding, dtype=np.float32)

    q = (
        Query(f"@embedding:[VECTOR_RANGE {max_distance} $vec]")
        .sort_by("__embedding_score")
        .return_fields("title", "__embedding_score")
        .dialect(2)
    )

    results = r.ft(index_name).search(
        q, query_params={"vec": query_emb.tobytes()}
    )

    docs = []
    print(f"\nRange Search: '{query_text}' (max distance: {max_distance})")
    print(f"  Found {results.total} documents within range.")
    for doc in results.docs:
        score = getattr(doc, "__embedding_score", "N/A")
        print(f"  {doc.title} — score: {score}")
        docs.append({"id": doc.id, "title": doc.title})
    return docs


# =============================================================================
# Example 6: Hybrid Search (Vector + Text Filter)
# =============================================================================
def hybrid_text_vector_search(
    r: redis.Redis,
    openai_client: AzureOpenAI,
    query_text: str,
    text_filter: str,
    k: int = 5,
    index_name: str = "idx:docs",
):
    """Combine full-text filter with vector similarity."""
    response = openai_client.embeddings.create(
        input=query_text, model="text-embedding-3-small"
    )
    query_emb = np.array(response.data[0].embedding, dtype=np.float32)

    # Text filter on 'content' field + vector KNN
    q = (
        Query(
            f"(@content:{text_filter})=>[KNN {k} @embedding $vec AS distance]"
        )
        .sort_by("distance")
        .return_fields("title", "content", "distance")
        .dialect(2)
    )

    results = r.ft(index_name).search(
        q, query_params={"vec": query_emb.tobytes()}
    )

    print(f"\nHybrid Search: vector='{query_text}', text='{text_filter}'")
    for doc in results.docs:
        print(f"  {doc.title} — distance: {doc.distance}")


# =============================================================================
# Main
# =============================================================================
if __name__ == "__main__":
    # Connect to Redis Enterprise
    r = redis.Redis(
        host=os.environ.get("REDIS_HOST", "localhost"),
        port=int(os.environ.get("REDIS_PORT", "10000")),
        password=os.environ.get("REDIS_KEY", ""),
        ssl=True,
    )

    openai_client = AzureOpenAI(
        azure_endpoint=os.environ["AZURE_OPENAI_ENDPOINT"],
        api_key=os.environ["AZURE_OPENAI_API_KEY"],
        api_version="2024-02-01",
    )

    # Setup
    print("=== Setup ===")
    create_index(r)

    documents = [
        {"title": "pgvector", "content": "PostgreSQL vector extension for similarity search", "category": "database"},
        {"title": "Redis Search", "content": "In-memory vector similarity using RediSearch", "category": "database"},
        {"title": "Azure AI", "content": "AI and machine learning services on Azure cloud", "category": "ai"},
        {"title": "RAG Pipeline", "content": "Retrieval-augmented generation with vector search", "category": "architecture"},
    ]
    store_documents(r, openai_client, documents)

    # Searches
    knn_search(r, openai_client, "vector database for AI")
    filtered_search(r, openai_client, "similarity search", category="database")
    range_search(r, openai_client, "machine learning on cloud", max_distance=0.4)
    hybrid_text_vector_search(r, openai_client, "search technology", text_filter="vector")
```

### Step 6.7 — Commit Redis Vector Storage

- [ ] Stage and commit all files in `04-azure-managed-redis/03-redis-vector-storage/`:

```bash
git add 04-azure-managed-redis/03-redis-vector-storage/
git commit -m "Add Redis Vector Storage study content (AI-200 Chunk 3)

Complete 5-file treatment covering Redis vector similarity search with
RediSearch, HNSW and FLAT indexes, KNN and range queries, hybrid filtering,
and redis-py Python integration."
```

---

## Completion Checklist

After completing all six task blocks, verify the following:

- [ ] `03-postgresql-vector-search/01-postgresql-fundamentals/` — 5 files + code-examples/
- [ ] `03-postgresql-vector-search/02-pgvector-embeddings/` — 5 files + code-examples/
- [ ] `03-postgresql-vector-search/03-vector-search-optimization/` — 5 files + code-examples/
- [ ] `04-azure-managed-redis/01-redis-data-operations/` — 5 files + code-examples/
- [ ] `04-azure-managed-redis/02-redis-event-messaging/` — 5 files + code-examples/
- [ ] `04-azure-managed-redis/03-redis-vector-storage/` — 5 files + code-examples/

### Validation Command

```bash
# Verify all files are present
for dir in \
  03-postgresql-vector-search/01-postgresql-fundamentals \
  03-postgresql-vector-search/02-pgvector-embeddings \
  03-postgresql-vector-search/03-vector-search-optimization \
  04-azure-managed-redis/01-redis-data-operations \
  04-azure-managed-redis/02-redis-event-messaging \
  04-azure-managed-redis/03-redis-vector-storage; do
  echo "--- $dir ---"
  ls "$dir"/README.md "$dir"/notes.md "$dir"/cheat-sheet.md \
     "$dir"/practice-questions.md "$dir"/hands-on-lab.md \
     "$dir"/code-examples/ 2>&1
done
```

### Expected File Count

- 6 topics x 5 files = 30 markdown files
- 6 code example files (1 per topic)
- **Total: 36 new files**
- **Total commits: 6** (one per topic)
