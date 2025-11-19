using Cortex.Domain.Entities;

namespace Cortex.Domain.Interfaces;

/// <summary>
/// Interface for vector database operations (Qdrant)
/// </summary>
public interface IVectorStore
{
    Task InitializeCollectionAsync(CancellationToken cancellationToken = default);
    Task<bool> CollectionExistsAsync(CancellationToken cancellationToken = default);
    Task<bool> DocumentExistsByHashAsync(string fileHash, CancellationToken cancellationToken = default);
    Task StoreVectorsAsync(
        List<float[]> vectors,
        List<Dictionary<string, object>> payloads,
        CancellationToken cancellationToken = default);
    Task<List<SearchResult>> SearchAsync(
        float[] queryVector,
        List<string> allowedGroups,
        int limit = 5,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Represents a search result from the vector store
/// </summary>
public class SearchResult
{
    public float Score { get; set; }
    public string Content { get; set; } = string.Empty;
    public string SourceFile { get; set; } = string.Empty;
    public Dictionary<string, object> Metadata { get; set; } = new();
}
