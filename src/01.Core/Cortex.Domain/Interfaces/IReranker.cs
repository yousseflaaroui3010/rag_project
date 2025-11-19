namespace Cortex.Domain.Interfaces;

/// <summary>
/// Interface for reranking search results using ML.NET
/// Improves relevance based on user feedback and semantic similarity
/// </summary>
public interface IReranker
{
    Task<List<SearchResult>> RerankAsync(
        string query,
        List<SearchResult> results,
        CancellationToken cancellationToken = default);

    Task TrainAsync(
        List<TrainingExample> trainingData,
        CancellationToken cancellationToken = default);

    Task<float> GetConfidenceScoreAsync(
        string query,
        string content,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Training example for ML.NET reranker
/// </summary>
public class TrainingExample
{
    public string Query { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public float Label { get; set; } // 1.0 for positive feedback, 0.0 for negative
    public float InitialScore { get; set; } // Original similarity score
}
