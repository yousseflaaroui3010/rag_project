namespace Cortex.Domain.Entities;

/// <summary>
/// Represents a message in the chat conversation with full context and feedback
/// </summary>
public class ChatMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ConversationId { get; set; } = Guid.NewGuid();
    public string Username { get; set; } = string.Empty;
    public string Query { get; set; } = string.Empty;
    public string Response { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Source documents used to generate the response (for basic tracking)
    /// </summary>
    public List<string> SourceDocuments { get; set; } = new();

    /// <summary>
    /// Detailed source chunks with content and scores (for citations)
    /// </summary>
    public List<SourceChunk> SourceChunks { get; set; } = new();

    /// <summary>
    /// User feedback (true = thumbs up, false = thumbs down, null = no feedback)
    /// </summary>
    public bool? UserFeedback { get; set; }

    /// <summary>
    /// Timestamp when feedback was provided
    /// </summary>
    public DateTime? FeedbackTimestamp { get; set; }

    /// <summary>
    /// Confidence score from ML.NET reranking (0-1)
    /// </summary>
    public float? ConfidenceScore { get; set; }

    /// <summary>
    /// Context from previous messages in the conversation (for multi-turn chat)
    /// </summary>
    public List<string> ConversationContext { get; set; } = new();

    /// <summary>
    /// Metadata for ML.NET training and analytics
    /// </summary>
    public Dictionary<string, object> Metadata { get; set; } = new();
}

/// <summary>
/// Represents a source chunk used for generating a response
/// </summary>
public class SourceChunk
{
    public string Content { get; set; } = string.Empty;
    public string SourceFile { get; set; } = string.Empty;
    public float RelevanceScore { get; set; }
    public int ChunkIndex { get; set; }
    public DateTime IngestionDate { get; set; }
}
