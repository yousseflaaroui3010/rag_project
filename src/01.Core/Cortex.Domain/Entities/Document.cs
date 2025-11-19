using Cortex.Domain.Enums;

namespace Cortex.Domain.Entities;

/// <summary>
/// Represents a document that has been ingested into the system
/// </summary>
public class Document
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public FileType FileType { get; set; }
    public string FileHash { get; set; } = string.Empty;
    public DateTime IngestionDate { get; set; } = DateTime.UtcNow;
    public List<string> AllowedGroups { get; set; } = new();

    /// <summary>
    /// Number of chunks/vectors created from this document
    /// </summary>
    public int ChunkCount { get; set; }
}
