# Cheat Sheet --- Cosmos DB for NoSQL with AI Focus

## Azure CLI --- Cosmos DB Commands

```bash
# Create a Cosmos DB account
az cosmosdb create --name mycosmosai --resource-group myRG \
  --default-consistency-level Session --locations regionName=eastus

# Create a database with autoscale
az cosmosdb sql database create --account-name mycosmosai \
  --resource-group myRG --name EmbeddingsDB \
  --max-throughput 4000

# Create a container with partition key (vector policy requires REST/SDK)
az cosmosdb sql container create --account-name mycosmosai \
  --resource-group myRG --database-name EmbeddingsDB \
  --name Embeddings --partition-key-path "/tenantId" \
  --max-throughput 4000

# List databases
az cosmosdb sql database list --account-name mycosmosai \
  --resource-group myRG --output table

# List containers
az cosmosdb sql container list --account-name mycosmosai \
  --resource-group myRG --database-name EmbeddingsDB --output table

# Show container details (including indexing policy)
az cosmosdb sql container show --account-name mycosmosai \
  --resource-group myRG --database-name EmbeddingsDB \
  --name Embeddings

# Update indexing policy from JSON file
az cosmosdb sql container update --account-name mycosmosai \
  --resource-group myRG --database-name EmbeddingsDB \
  --name Embeddings --idx @indexing-policy.json

# Show account keys
az cosmosdb keys list --name mycosmosai --resource-group myRG

# Show connection strings
az cosmosdb keys list --name mycosmosai --resource-group myRG --type connection-strings

# Add a region
az cosmosdb update --name mycosmosai --resource-group myRG \
  --locations regionName=eastus failoverPriority=0 \
  --locations regionName=westeurope failoverPriority=1

# Change consistency level
az cosmosdb update --name mycosmosai --resource-group myRG \
  --default-consistency-level BoundedStaleness

# Delete account
az cosmosdb delete --name mycosmosai --resource-group myRG --yes
```

## Vector Index Types --- Quick Reference

| Index Type | Dataset Size | Accuracy | Latency | Use Case |
|-----------|-------------|----------|---------|----------|
| `flat` | < 5,000 items/partition | Exact (100%) | Higher | Dev/test, small datasets |
| `quantizedFlat` | Medium | ~95% | Medium | Memory-constrained scenarios |
| `diskANN` | Large (production) | ~95-98% | Lowest | Production RAG, large-scale AI |

## Distance Functions

| Function | Range | Similarity | Use Case |
|----------|-------|-----------|----------|
| `cosine` | 0 to 2 | Lower = more similar | Text embeddings (most common) |
| `euclidean` | 0 to infinity | Lower = more similar | Spatial/numeric data |
| `dotproduct` | -infinity to infinity | Higher = more similar | Normalized vectors |

## Consistency Levels --- Quick Reference

| Level | RU Cost (Read) | Multi-Region Write | AI Use Case |
|-------|---------------|-------------------|-------------|
| Strong | 2x | Not available | Financial AI (rare) |
| Bounded Staleness | 2x | Yes | Multi-region RAG with ordering |
| **Session (default)** | **1x** | **Yes** | **Most AI apps, chat, RAG** |
| Consistent Prefix | 1x | Yes | Event-sourced AI pipelines |
| Eventual | 1x | Yes | Analytics, recommendation caches |

## Throughput Models

| Model | Min RU/s | Scaling | Best For |
|-------|---------|---------|----------|
| Provisioned | 400 | Manual | Predictable workloads |
| Autoscale | 10% of max | 10%-100% | Variable RAG patterns |
| Serverless | N/A | Burst to 5,000 | Dev/test only |

## RU Cost Estimates

| Operation | ~RU Cost |
|-----------|---------|
| Point read (1 KB) | 1 |
| Write (1 KB, no embedding) | 5-6 |
| Write (with 1536-dim embedding) | 10-20 |
| Single-partition query | ~3 |
| Vector search (10 results, diskANN) | 10-50 |

## Vector Search SQL Syntax

```sql
-- Basic vector search
SELECT TOP 10 c.id, c.text,
  VectorDistance(c.embedding, @queryVector) AS score
FROM c
ORDER BY VectorDistance(c.embedding, @queryVector)

-- Filtered vector search (single partition)
SELECT TOP 5 c.id, c.text, c.source,
  VectorDistance(c.embedding, @queryVector) AS score
FROM c
WHERE c.tenantId = @tenantId AND c.documentType = 'technical'
ORDER BY VectorDistance(c.embedding, @queryVector)
```

## Vector Embedding Policy JSON

```json
{
  "vectorEmbeddings": [
    {
      "path": "/embedding",
      "dataType": "float32",
      "dimensions": 1536,
      "distanceFunction": "cosine"
    }
  ]
}
```

## Vector Indexing Policy JSON

```json
{
  "indexingMode": "consistent",
  "automatic": true,
  "includedPaths": [
    { "path": "/tenantId/?" },
    { "path": "/documentType/?" }
  ],
  "excludedPaths": [{ "path": "/*" }],
  "vectorIndexes": [
    { "path": "/embedding", "type": "diskANN" }
  ]
}
```

## Key Item Limits

| Limit | Value |
|-------|-------|
| Max item size | 2 MB |
| Max logical partition size | 20 GB |
| Max RU/s per physical partition | 10,000 |
| Max accounts per subscription | 50 |
| Hierarchical partition key levels | 3 |

## Common Exam Gotchas

1. **DiskANN is recommended for production RAG** --- flat is only for small datasets or exact-match requirements.
2. **Exclude embedding paths from regular indexing** --- otherwise write RU costs increase significantly.
3. **Vector policy is set at container creation** --- changing it requires creating a new container.
4. **Session consistency is the default** and is the best choice for most AI chat/RAG workloads.
5. **Strong consistency is not available** with multi-region writes.
6. **Point reads are 1 RU** for 1 KB --- always cheaper than queries or vector searches.
7. **Change feed does not capture deletes** --- use soft-delete pattern for AI index synchronization.
8. **Lease container for change feed must have partition key `/id`**.
9. **Cross-partition vector searches cost more RUs** --- design partition keys to scope most searches.
10. **Serverless mode is single-region only** --- not suitable for production AI applications requiring global distribution.
