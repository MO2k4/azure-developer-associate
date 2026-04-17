# =============================================================================
# PostgreSQL Fundamentals - Python psycopg Examples
# pip install: psycopg[binary] psycopg_pool azure-identity
# =============================================================================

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
