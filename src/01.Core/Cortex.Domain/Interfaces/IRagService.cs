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

    /// <summary>
    /// Ask a question with conversation context support (Phase 3)
    /// </summary>
    Task<ChatMessage> AskQuestionWithContextAsync(
        string query,
        User user,
        Guid? conversationId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Stream a question with conversation context support (Phase 3)
    /// </summary>
    IAsyncEnumerable<string> AskQuestionWithContextStreamAsync(
        string query,
        User user,
        Guid conversationId,
        CancellationToken cancellationToken = default);

    Task<Document> IngestDocumentAsync(
        string filePath,
        CancellationToken cancellationToken = default);
}
