using Cortex.Domain.Entities;

namespace Cortex.Domain.Interfaces;

/// <summary>
/// Main interface for RAG (Retrieval Augmented Generation) operations
/// </summary>
public interface IRagService
{
    Task<string> AskQuestionAsync(
        string query,
        User user,
        CancellationToken cancellationToken = default);

    IAsyncEnumerable<string> AskQuestionStreamAsync(
        string query,
        User user,
        CancellationToken cancellationToken = default);

    Task<Document> IngestDocumentAsync(
        string filePath,
        CancellationToken cancellationToken = default);
}
