using Cortex.Domain.Enums;

namespace Cortex.Domain.Interfaces;

/// <summary>
/// Interface for extracting text content from various file types
/// </summary>
public interface IFileExtractor
{
    FileType SupportedType { get; }
    Task<List<string>> ExtractChunksAsync(string filePath, CancellationToken cancellationToken = default);
    bool CanExtract(string filePath);
}
