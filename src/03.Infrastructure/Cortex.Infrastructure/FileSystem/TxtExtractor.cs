using Cortex.Domain.Enums;
using Cortex.Domain.Interfaces;

namespace Cortex.Infrastructure.FileSystem;

/// <summary>
/// Extracts content from plain text files
/// </summary>
public class TxtExtractor : IFileExtractor
{
    private const int ChunkSize = 1000; // Characters per chunk
    private const int ChunkOverlap = 200; // Overlap for context continuity

    public FileType SupportedType => FileType.TXT;

    public bool CanExtract(string filePath)
    {
        return Path.GetExtension(filePath).Equals(".txt", StringComparison.OrdinalIgnoreCase);
    }

    public async Task<List<string>> ExtractChunksAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var chunks = new List<string>();
        var content = await File.ReadAllTextAsync(filePath, cancellationToken);

        if (string.IsNullOrWhiteSpace(content))
        {
            return chunks;
        }

        // Split into chunks with overlap
        for (int i = 0; i < content.Length; i += ChunkSize - ChunkOverlap)
        {
            var chunkLength = Math.Min(ChunkSize, content.Length - i);
            var chunk = content.Substring(i, chunkLength).Trim();

            if (!string.IsNullOrWhiteSpace(chunk))
            {
                chunks.Add(chunk);
            }

            // Break if we've reached the end
            if (i + chunkLength >= content.Length)
            {
                break;
            }
        }

        return chunks;
    }
}
