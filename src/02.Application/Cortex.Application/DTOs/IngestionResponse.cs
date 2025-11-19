namespace Cortex.Application.DTOs;

/// <summary>
/// Response DTO for document ingestion
/// </summary>
public class IngestionResponse
{
    public bool Success { get; set; }
    public string FileName { get; set; } = string.Empty;
    public int ChunksCreated { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime IngestionDate { get; set; } = DateTime.UtcNow;
}
