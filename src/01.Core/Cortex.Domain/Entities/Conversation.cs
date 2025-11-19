namespace Cortex.Domain.Entities;

/// <summary>
/// Represents a multi-turn conversation session
/// </summary>
public class Conversation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Username { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastUpdatedAt { get; set; } = DateTime.UtcNow;
    public List<ChatMessage> Messages { get; set; } = new();
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Overall feedback score for the conversation (average of all message feedbacks)
    /// </summary>
    public float? AverageFeedbackScore { get; set; }

    /// <summary>
    /// Number of messages in the conversation
    /// </summary>
    public int MessageCount => Messages.Count;

    /// <summary>
    /// Tags or categories for the conversation (e.g., "HR", "Engineering")
    /// </summary>
    public List<string> Tags { get; set; } = new();
}
