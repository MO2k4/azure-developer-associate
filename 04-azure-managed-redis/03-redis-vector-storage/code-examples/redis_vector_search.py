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
