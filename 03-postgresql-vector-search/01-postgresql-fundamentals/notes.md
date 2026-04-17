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
