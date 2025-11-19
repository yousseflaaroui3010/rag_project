namespace Cortex.Application.DTOs;

/// <summary>
/// Response DTO for chat queries
/// </summary>
public class ChatResponse
{
    public string Answer { get; set; } = string.Empty;
    public List<string> SourceDocuments { get; set; } = new();
    public int DocumentsRetrieved { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public bool Success { get; set; } = true;
    public string? ErrorMessage { get; set; }
}
