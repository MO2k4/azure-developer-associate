// VectorSearchExample.cs
// Demonstrates Cosmos DB vector search patterns for RAG applications

using Microsoft.Azure.Cosmos;

namespace CosmosVectorSearch;

/// <summary>
/// Document model with embedding vector for RAG retrieval
/// </summary>
public record EmbeddingDocument(
    string Id,
    string TenantId,
    string Text,
    string Source,
    string DocumentType,
    float[] Embedding,
    DocumentMetadata Metadata);

public record DocumentMetadata(
    DateTime CreatedAt,
    int TokenCount);

public record SearchResult(
    string Id,
    string Text,
    string Source,
    double Score);

public class VectorSearchService : IDisposable
{
    private readonly CosmosClient _client;
    private readonly Container _container;

    public VectorSearchService(string connectionString, string databaseName, string containerName)
    {
        // Singleton pattern: create one CosmosClient per application
        _client = new CosmosClient(connectionString, new CosmosClientOptions
        {
            ConnectionMode = ConnectionMode.Direct,  // Recommended for lowest latency
            ConsistencyLevel = ConsistencyLevel.Session
        });
        _container = _client.GetContainer(databaseName, containerName);
    }

    /// <summary>
    /// Creates a container with vector search support (DiskANN index, cosine distance)
    /// Must be called once during setup --- vector policy cannot be changed after creation
    /// </summary>
    public async Task<Container> CreateVectorContainerAsync(string databaseName, string containerName)
    {
        Database database = _client.GetDatabase(databaseName);

        var properties = new ContainerProperties(containerName, "/tenantId")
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
                VectorIndexes =
                {
                    new VectorIndexPath { Path = "/embedding", Type = VectorIndexType.DiskANN }
                },
                // Only index properties used in WHERE filters
                IncludedPaths =
                {
                    new IncludedPath { Path = "/tenantId/?" },
                    new IncludedPath { Path = "/documentType/?" },
                    new IncludedPath { Path = "/source/?" }
                },
                // Exclude everything else to minimize write RU cost
                ExcludedPaths = { new ExcludedPath { Path = "/*" } }
            }
        };

        return await database.CreateContainerIfNotExistsAsync(properties, throughput: 1000);
    }

    /// <summary>
    /// Upsert a document with its embedding vector
    /// </summary>
    public async Task<double> UpsertDocumentAsync(EmbeddingDocument document)
    {
        var response = await _container.UpsertItemAsync(document, new PartitionKey(document.TenantId));
        return response.RequestCharge;
    }

    /// <summary>
    /// Perform vector similarity search within a tenant's documents
    /// </summary>
    public async Task<List<SearchResult>> VectorSearchAsync(
        string tenantId, float[] queryEmbedding, int topN = 10)
    {
        var query = new QueryDefinition(
            "SELECT TOP @topN c.id, c.text, c.source, " +
            "VectorDistance(c.embedding, @embedding) AS score " +
            "FROM c WHERE c.tenantId = @tenantId " +
            "ORDER BY VectorDistance(c.embedding, @embedding)")
            .WithParameter("@topN", topN)
            .WithParameter("@embedding", queryEmbedding)
            .WithParameter("@tenantId", tenantId);

        var results = new List<SearchResult>();
        using var iterator = _container.GetItemQueryIterator<SearchResult>(query);

        while (iterator.HasMoreResults)
        {
            var response = await iterator.ReadNextAsync();
            results.AddRange(response);
        }

        return results;
    }

    /// <summary>
    /// Filtered vector search --- scope to specific document types
    /// </summary>
    public async Task<List<SearchResult>> FilteredVectorSearchAsync(
        string tenantId, string documentType, float[] queryEmbedding, int topN = 5)
    {
        var query = new QueryDefinition(
            "SELECT TOP @topN c.id, c.text, c.source, " +
            "VectorDistance(c.embedding, @embedding) AS score " +
            "FROM c WHERE c.tenantId = @tenantId AND c.documentType = @docType " +
            "ORDER BY VectorDistance(c.embedding, @embedding)")
            .WithParameter("@topN", topN)
            .WithParameter("@embedding", queryEmbedding)
            .WithParameter("@tenantId", tenantId)
            .WithParameter("@docType", documentType);

        var results = new List<SearchResult>();
        using var iterator = _container.GetItemQueryIterator<SearchResult>(query);

        while (iterator.HasMoreResults)
        {
            var response = await iterator.ReadNextAsync();
            results.AddRange(response);
        }

        return results;
    }

    /// <summary>
    /// Point read --- most efficient retrieval (1 RU for 1 KB item)
    /// Use after vector search returns IDs to fetch full documents
    /// </summary>
    public async Task<EmbeddingDocument?> GetDocumentByIdAsync(string id, string tenantId)
    {
        try
        {
            var response = await _container.ReadItemAsync<EmbeddingDocument>(
                id, new PartitionKey(tenantId));
            return response.Resource;
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public void Dispose() => _client.Dispose();
}
