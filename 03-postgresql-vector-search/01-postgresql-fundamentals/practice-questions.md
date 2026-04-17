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
