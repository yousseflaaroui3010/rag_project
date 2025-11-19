using Cortex.Domain.Entities;
using Cortex.Domain.Interfaces;
using System.Text.Json;

namespace Cortex.Infrastructure.Persistence;

/// <summary>
/// JSON file-based implementation of conversation storage
/// Stores conversations in a local JSON file for Phase 3
/// </summary>
public class JsonConversationStore : IConversationStore
{
    private readonly string _storageFilePath;
    private readonly SemaphoreSlim _fileLock = new(1, 1);
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public JsonConversationStore(string storageFilePath = "conversations.json")
    {
        _storageFilePath = storageFilePath;
    }

    public async Task<Conversation> CreateConversationAsync(string username, string title, CancellationToken cancellationToken = default)
    {
        var conversation = new Conversation
        {
            Id = Guid.NewGuid(),
            Username = username,
            Title = string.IsNullOrWhiteSpace(title) ? $"Conversation - {DateTime.Now:yyyy-MM-dd HH:mm}" : title,
            StartedAt = DateTime.UtcNow,
            LastUpdatedAt = DateTime.UtcNow,
            IsActive = true
        };

        await SaveConversationAsync(conversation, cancellationToken);
        return conversation;
    }

    public async Task<Conversation?> GetConversationAsync(Guid conversationId, CancellationToken cancellationToken = default)
    {
        var conversations = await LoadAllConversationsAsync(cancellationToken);
        return conversations.FirstOrDefault(c => c.Id == conversationId);
    }

    public async Task<List<Conversation>> GetUserConversationsAsync(string username, int limit = 10, CancellationToken cancellationToken = default)
    {
        var conversations = await LoadAllConversationsAsync(cancellationToken);
        return conversations
            .Where(c => c.Username.Equals(username, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(c => c.LastUpdatedAt)
            .Take(limit)
            .ToList();
    }

    public async Task AddMessageAsync(Guid conversationId, ChatMessage message, CancellationToken cancellationToken = default)
    {
        var conversation = await GetConversationAsync(conversationId, cancellationToken);
        if (conversation == null)
        {
            throw new InvalidOperationException($"Conversation {conversationId} not found");
        }

        message.ConversationId = conversationId;
        conversation.Messages.Add(message);
        conversation.LastUpdatedAt = DateTime.UtcNow;

        // Update average feedback score
        var feedbackMessages = conversation.Messages.Where(m => m.UserFeedback.HasValue).ToList();
        if (feedbackMessages.Any())
        {
            conversation.AverageFeedbackScore = feedbackMessages.Average(m => m.UserFeedback!.Value ? 1.0f : 0.0f);
        }

        await SaveConversationAsync(conversation, cancellationToken);
    }

    public async Task UpdateMessageFeedbackAsync(Guid messageId, bool feedback, CancellationToken cancellationToken = default)
    {
        var conversations = await LoadAllConversationsAsync(cancellationToken);

        foreach (var conversation in conversations)
        {
            var message = conversation.Messages.FirstOrDefault(m => m.Id == messageId);
            if (message != null)
            {
                message.UserFeedback = feedback;
                message.FeedbackTimestamp = DateTime.UtcNow;

                // Recalculate average feedback score
                var feedbackMessages = conversation.Messages.Where(m => m.UserFeedback.HasValue).ToList();
                if (feedbackMessages.Any())
                {
                    conversation.AverageFeedbackScore = feedbackMessages.Average(m => m.UserFeedback!.Value ? 1.0f : 0.0f);
                }

                await SaveAllConversationsAsync(conversations, cancellationToken);
                return;
            }
        }

        throw new InvalidOperationException($"Message {messageId} not found");
    }

    public async Task<List<ChatMessage>> GetConversationMessagesAsync(Guid conversationId, CancellationToken cancellationToken = default)
    {
        var conversation = await GetConversationAsync(conversationId, cancellationToken);
        return conversation?.Messages ?? new List<ChatMessage>();
    }

    public async Task<List<ChatMessage>> GetMessagesWithFeedbackAsync(CancellationToken cancellationToken = default)
    {
        var conversations = await LoadAllConversationsAsync(cancellationToken);
        return conversations
            .SelectMany(c => c.Messages)
            .Where(m => m.UserFeedback.HasValue)
            .OrderBy(m => m.Timestamp)
            .ToList();
    }

    public async Task SaveConversationAsync(Conversation conversation, CancellationToken cancellationToken = default)
    {
        var conversations = await LoadAllConversationsAsync(cancellationToken);

        var existingIndex = conversations.FindIndex(c => c.Id == conversation.Id);
        if (existingIndex >= 0)
        {
            conversations[existingIndex] = conversation;
        }
        else
        {
            conversations.Add(conversation);
        }

        await SaveAllConversationsAsync(conversations, cancellationToken);
    }

    public async Task DeleteConversationAsync(Guid conversationId, CancellationToken cancellationToken = default)
    {
        var conversations = await LoadAllConversationsAsync(cancellationToken);
        conversations.RemoveAll(c => c.Id == conversationId);
        await SaveAllConversationsAsync(conversations, cancellationToken);
    }

    private async Task<List<Conversation>> LoadAllConversationsAsync(CancellationToken cancellationToken)
    {
        await _fileLock.WaitAsync(cancellationToken);
        try
        {
            if (!File.Exists(_storageFilePath))
            {
                return new List<Conversation>();
            }

            var json = await File.ReadAllTextAsync(_storageFilePath, cancellationToken);
            return JsonSerializer.Deserialize<List<Conversation>>(json, _jsonOptions) ?? new List<Conversation>();
        }
        finally
        {
            _fileLock.Release();
        }
    }

    private async Task SaveAllConversationsAsync(List<Conversation> conversations, CancellationToken cancellationToken)
    {
        await _fileLock.WaitAsync(cancellationToken);
        try
        {
            var json = JsonSerializer.Serialize(conversations, _jsonOptions);
            await File.WriteAllTextAsync(_storageFilePath, json, cancellationToken);
        }
        finally
        {
            _fileLock.Release();
        }
    }
}
