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
