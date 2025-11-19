namespace Cortex.Application.DTOs;

/// <summary>
/// Request DTO for chat queries
/// </summary>
public class ChatRequest
{
    public string Query { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public bool StreamResponse { get; set; } = false;
}
