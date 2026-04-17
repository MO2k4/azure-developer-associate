# Hands-On Lab --- Cosmos DB for NoSQL with AI Focus

## Prerequisites

- An active Azure subscription
- Azure CLI installed and configured (`az login`)
- .NET 8 SDK installed
- A terminal (bash, zsh, or PowerShell)

### Initial Setup

```bash
# Set variables used across all labs
RESOURCE_GROUP="ai200-cosmos-lab"
LOCATION="eastus"
ACCOUNT_NAME="ai200cosmos$RANDOM"

# Create the resource group
az group create --name $RESOURCE_GROUP --location $LOCATION
```

**Expected output:**
```json
{
  "id": "/subscriptions/.../resourceGroups/ai200-cosmos-lab",
  "location": "eastus",
  "name": "ai200-cosmos-lab",
  "properties": {
    "provisioningState": "Succeeded"
  }
}
```

---

## Lab 1: Create a Cosmos DB Account with Vector Search Support

### Objective

Create a Cosmos DB for NoSQL account, database, and container configured for vector search with DiskANN indexing.

### Step 1.1: Create the Cosmos DB Account

```bash
az cosmosdb create \
  --name $ACCOUNT_NAME \
  --resource-group $RESOURCE_GROUP \
  --default-consistency-level Session \
  --locations regionName=$LOCATION failoverPriority=0 \
  --capabilities EnableNoSQLVectorSearch
```

**Expected output (truncated):**
```json
{
  "name": "ai200cosmos12345",
  "kind": "GlobalDocumentDB",
  "location": "East US",
  "properties": {
    "consistencyPolicy": {
      "defaultConsistencyLevel": "Session"
    },
    "provisioningState": "Succeeded"
  }
}
```

### Step 1.2: Create the Database

```bash
az cosmosdb sql database create \
  --account-name $ACCOUNT_NAME \
  --resource-group $RESOURCE_GROUP \
  --name EmbeddingsDB \
  --max-throughput 4000
```

### Step 1.3: Create a .NET Console App for Container Setup

The vector embedding policy requires the SDK (not CLI) to configure.

```bash
mkdir -p /tmp/cosmos-vector-lab && cd /tmp/cosmos-vector-lab
dotnet new console -n CosmosVectorLab
cd CosmosVectorLab
dotnet add package Microsoft.Azure.Cosmos --version 3.41.0
```

### Step 1.4: Create the Container with Vector Policy

Replace the contents of `Program.cs`:

```csharp
using Microsoft.Azure.Cosmos;

// Get connection string from: az cosmosdb keys list --name <account> --resource-group <rg> --type connection-strings
string connectionString = Environment.GetEnvironmentVariable("COSMOS_CONNECTION")
    ?? throw new InvalidOperationException("Set COSMOS_CONNECTION environment variable");

using var client = new CosmosClient(connectionString);
Database database = client.GetDatabase("EmbeddingsDB");

var containerProperties = new ContainerProperties("Embeddings", "/tenantId")
{
    VectorEmbeddingPolicy = new VectorEmbeddingPolicy(new[]
    {
        new Embedding
        {
            Path = "/embedding",
            DataType = VectorDataType.Float32,
            Dimensions = 1536,
            DistanceFunction = DistanceFunction.Cosine
        }
    }),
    IndexingPolicy = new IndexingPolicy
    {
        VectorIndexes = { new VectorIndexPath { Path = "/embedding", Type = VectorIndexType.DiskANN } },
        IncludedPaths = { new IncludedPath { Path = "/tenantId/?" }, new IncludedPath { Path = "/documentType/?" } },
        ExcludedPaths = { new ExcludedPath { Path = "/*" } }
    }
};

Container container = await database.CreateContainerIfNotExistsAsync(containerProperties, throughput: 1000);
Console.WriteLine($"Container created: {container.Id}");
```

```bash
# Set connection string and run
COSMOS_CONNECTION=$(az cosmosdb keys list --name $ACCOUNT_NAME \
  --resource-group $RESOURCE_GROUP --type connection-strings \
  --query "connectionStrings[0].connectionString" -o tsv)

export COSMOS_CONNECTION
dotnet run
```

**Expected output:**
```
Container created: Embeddings
```

---

## Lab 2: Insert Documents with Embeddings and Perform Vector Search

### Objective

Insert sample documents with mock embeddings and execute vector similarity searches.

### Step 2.1: Add Sample Documents

Update `Program.cs` to add document insertion after container creation:

```csharp
// After container creation from Lab 1...
Container container = client.GetContainer("EmbeddingsDB", "Embeddings");

// Insert sample documents with mock embeddings (1536 dimensions)
var random = new Random(42);
float[] GenerateMockEmbedding() => Enumerable.Range(0, 1536).Select(_ => (float)(random.NextDouble() * 2 - 1)).ToArray();

var documents = new[]
{
    new { id = "doc-001", tenantId = "tenant-A", text = "Azure Functions supports HTTP, timer, and queue triggers", documentType = "technical", embedding = GenerateMockEmbedding() },
    new { id = "doc-002", tenantId = "tenant-A", text = "Cosmos DB provides five consistency levels from strong to eventual", documentType = "technical", embedding = GenerateMockEmbedding() },
    new { id = "doc-003", tenantId = "tenant-A", text = "Azure Blob Storage offers hot, cool, cold, and archive tiers", documentType = "technical", embedding = GenerateMockEmbedding() },
    new { id = "doc-004", tenantId = "tenant-B", text = "Service Bus supports queues, topics, and sessions", documentType = "technical", embedding = GenerateMockEmbedding() },
    new { id = "doc-005", tenantId = "tenant-A", text = "Event Grid uses a publish-subscribe model for event routing", documentType = "technical", embedding = GenerateMockEmbedding() },
};

foreach (var doc in documents)
{
    var response = await container.UpsertItemAsync(doc, new PartitionKey(doc.tenantId));
    Console.WriteLine($"Inserted {doc.id} - RU charge: {response.RequestCharge:F2}");
}
```

**Expected output:**
```
Inserted doc-001 - RU charge: 15.24
Inserted doc-002 - RU charge: 15.18
Inserted doc-003 - RU charge: 15.31
Inserted doc-004 - RU charge: 15.22
Inserted doc-005 - RU charge: 15.19
```

### Step 2.2: Perform a Vector Search

Add the following after the document insertion code:

```csharp
// Perform vector search within tenant-A
float[] queryEmbedding = GenerateMockEmbedding();

var query = new QueryDefinition(
    "SELECT TOP 3 c.id, c.text, VectorDistance(c.embedding, @embedding) AS score " +
    "FROM c WHERE c.tenantId = @tenantId ORDER BY VectorDistance(c.embedding, @embedding)")
    .WithParameter("@embedding", queryEmbedding)
    .WithParameter("@tenantId", "tenant-A");

Console.WriteLine("\n--- Vector Search Results (tenant-A) ---");
using var iterator = container.GetItemQueryIterator<dynamic>(query);
while (iterator.HasMoreResults)
{
    var response = await iterator.ReadNextAsync();
    Console.WriteLine($"Query RU charge: {response.RequestCharge:F2}");
    foreach (var item in response)
    {
        Console.WriteLine($"  {item.id}: score={item.score:F4} - {item.text}");
    }
}
```

**Expected output (scores will vary):**
```
--- Vector Search Results (tenant-A) ---
Query RU charge: 12.45
  doc-003: score=0.1234 - Azure Blob Storage offers hot, cool, cold, and archive tiers
  doc-001: score=0.2345 - Azure Functions supports HTTP, timer, and queue triggers
  doc-002: score=0.3456 - Cosmos DB provides five consistency levels from strong to eventual
```

### Step 2.3: Compare RU Costs --- Point Read vs Vector Search

```csharp
// Point read (most efficient)
var pointReadResponse = await container.ReadItemAsync<dynamic>("doc-001", new PartitionKey("tenant-A"));
Console.WriteLine($"\nPoint read RU charge: {pointReadResponse.RequestCharge:F2}");

// Single-partition query (no vector)
var simpleQuery = new QueryDefinition("SELECT c.id, c.text FROM c WHERE c.tenantId = @tenantId")
    .WithParameter("@tenantId", "tenant-A");

using var simpleIterator = container.GetItemQueryIterator<dynamic>(simpleQuery);
var simpleResponse = await simpleIterator.ReadNextAsync();
Console.WriteLine($"Simple query RU charge: {simpleResponse.RequestCharge:F2}");
Console.WriteLine($"Vector search RU charge: see above");
```

**Expected output:**
```
Point read RU charge: 1.00
Simple query RU charge: 2.89
Vector search RU charge: see above
```

---

## Cleanup

```bash
# Delete the resource group (removes all resources)
az group delete --name $RESOURCE_GROUP --yes --no-wait

# Clean up local files
rm -rf /tmp/cosmos-vector-lab

echo "Cleanup initiated. Resource group deletion runs in the background."
```

---

## Lab Summary

| Lab | Key Skills Practiced |
|-----|---------------------|
| Lab 1 | Cosmos DB account creation, vector embedding policy, DiskANN index configuration |
| Lab 2 | Embedding storage, vector similarity search, RU cost comparison across operation types |
