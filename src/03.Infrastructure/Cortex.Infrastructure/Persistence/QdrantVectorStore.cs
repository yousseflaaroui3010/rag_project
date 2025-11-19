using Cortex.Domain.Interfaces;
using System.Net.Http.Json;
using System.Text.Json;

namespace Cortex.Infrastructure.Persistence;

/// <summary>
/// Qdrant vector database implementation
/// Handles vector storage and similarity search with permission filtering
/// </summary>
public class QdrantVectorStore : IVectorStore
{
    private readonly HttpClient _httpClient;
    private readonly string _collectionName;
    private readonly int _vectorDimension;

    public QdrantVectorStore(string endpoint, string collectionName, int vectorDimension = 768)
    {
        _httpClient = new HttpClient { BaseAddress = new Uri(endpoint) };
        _collectionName = collectionName;
        _vectorDimension = vectorDimension;
    }

    public async Task InitializeCollectionAsync(CancellationToken cancellationToken = default)
    {
        // Check if collection exists
        if (await CollectionExistsAsync(cancellationToken))
        {
            return;
        }

        // Create collection
        var createRequest = new
        {
            vectors = new
            {
                size = _vectorDimension,
                distance = "Cosine"
            }
        };

        var response = await _httpClient.PutAsJsonAsync($"/collections/{_collectionName}", createRequest, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task<bool> CollectionExistsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync($"/collections/{_collectionName}", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> DocumentExistsByHashAsync(string fileHash, CancellationToken cancellationToken = default)
    {
        try
        {
            // Check if collection exists first
            if (!await CollectionExistsAsync(cancellationToken))
            {
                return false;
            }

            // Use scroll API to check if any points have this file_hash
            var scrollRequest = new
            {
                filter = new
                {
                    must = new[]
                    {
                        new
                        {
                            key = "file_hash",
                            match = new { value = fileHash }
                        }
                    }
                },
                limit = 1,
                with_payload = false,
                with_vector = false
            };

            var response = await _httpClient.PostAsJsonAsync($"/collections/{_collectionName}/points/scroll", scrollRequest, cancellationToken);
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<QdrantScrollResponse>(cancellationToken);
            return result?.Result?.Points?.Count > 0;
        }
        catch
        {
            return false;
        }
    }

    public async Task StoreVectorsAsync(
        List<float[]> vectors,
        List<Dictionary<string, object>> payloads,
        CancellationToken cancellationToken = default)
    {
        if (vectors.Count != payloads.Count)
        {
            throw new ArgumentException("Vectors and payloads must have the same count");
        }

        // Ensure collection exists
        await InitializeCollectionAsync(cancellationToken);

        // Prepare points for upsert
        var points = new List<object>();

        for (int i = 0; i < vectors.Count; i++)
        {
            points.Add(new
            {
                id = Guid.NewGuid().ToString(),
                vector = vectors[i],
                payload = payloads[i]
            });
        }

        var request = new
        {
            points = points
        };

        var response = await _httpClient.PutAsJsonAsync($"/collections/{_collectionName}/points", request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task<List<SearchResult>> SearchAsync(
        float[] queryVector,
        List<string> allowedGroups,
        int limit = 5,
        CancellationToken cancellationToken = default)
    {
        // Build filter for allowed groups (user's groups must intersect with document's allowed_groups)
        var filter = new
        {
            should = allowedGroups.Select(group => new
            {
                key = "allowed_groups",
                match = new { value = group }
            }).ToList()
        };

        var searchRequest = new
        {
            vector = queryVector,
            filter = filter,
            limit = limit,
            with_payload = true
        };

        var response = await _httpClient.PostAsJsonAsync($"/collections/{_collectionName}/points/search", searchRequest, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<QdrantSearchResponse>(cancellationToken);

        if (result?.Result == null)
        {
            return new List<SearchResult>();
        }

        return result.Result.Select(hit => new SearchResult
        {
            Score = hit.Score,
            Content = hit.Payload?.GetValueOrDefault("content")?.ToString() ?? "",
            SourceFile = hit.Payload?.GetValueOrDefault("source_file")?.ToString() ?? "",
            Metadata = hit.Payload ?? new Dictionary<string, object>()
        }).ToList();
    }

    // Response models for Qdrant API
    private class QdrantSearchResponse
    {
        public List<QdrantSearchHit>? Result { get; set; }
    }

    private class QdrantSearchHit
    {
        public string? Id { get; set; }
        public float Score { get; set; }
        public Dictionary<string, object>? Payload { get; set; }
    }

    private class QdrantScrollResponse
    {
        public QdrantScrollResult? Result { get; set; }
    }

    private class QdrantScrollResult
    {
        public List<QdrantPoint>? Points { get; set; }
    }

    private class QdrantPoint
    {
        public string? Id { get; set; }
    }
}
