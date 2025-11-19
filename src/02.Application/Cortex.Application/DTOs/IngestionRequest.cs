namespace Cortex.Application.DTOs;

/// <summary>
/// Request DTO for document ingestion
/// </summary>
public class IngestionRequest
{
    public string FilePath { get; set; } = string.Empty;
    public List<string>? OverrideAllowedGroups { get; set; }
}
