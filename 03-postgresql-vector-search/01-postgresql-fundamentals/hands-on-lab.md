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
