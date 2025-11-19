using Cortex.Domain.Entities;

namespace Cortex.Domain.Interfaces;

/// <summary>
/// Interface for storing and retrieving conversation history
/// </summary>
public interface IConversationStore
{
    Task<Conversation> CreateConversationAsync(string username, string title, CancellationToken cancellationToken = default);
    Task<Conversation?> GetConversationAsync(Guid conversationId, CancellationToken cancellationToken = default);
    Task<List<Conversation>> GetUserConversationsAsync(string username, int limit = 10, CancellationToken cancellationToken = default);
    Task AddMessageAsync(Guid conversationId, ChatMessage message, CancellationToken cancellationToken = default);
    Task UpdateMessageFeedbackAsync(Guid messageId, bool feedback, CancellationToken cancellationToken = default);
    Task<List<ChatMessage>> GetConversationMessagesAsync(Guid conversationId, CancellationToken cancellationToken = default);
    Task<List<ChatMessage>> GetMessagesWithFeedbackAsync(CancellationToken cancellationToken = default);
    Task SaveConversationAsync(Conversation conversation, CancellationToken cancellationToken = default);
    Task DeleteConversationAsync(Guid conversationId, CancellationToken cancellationToken = default);
}
