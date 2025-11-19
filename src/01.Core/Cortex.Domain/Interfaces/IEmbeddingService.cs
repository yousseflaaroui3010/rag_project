namespace Cortex.Domain.Interfaces;

/// <summary>
/// Interface for creating embeddings from text
/// </summary>
public interface IEmbeddingService
{
    Task<float[]> CreateEmbeddingAsync(string text, CancellationToken cancellationToken = default);
    Task<List<float[]>> CreateEmbeddingsAsync(List<string> texts, CancellationToken cancellationToken = default);
    int EmbeddingDimensions { get; }
}
