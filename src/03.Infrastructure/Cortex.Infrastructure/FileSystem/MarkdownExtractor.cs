using Cortex.Domain.Enums;
using Cortex.Domain.Interfaces;

namespace Cortex.Infrastructure.FileSystem;

/// <summary>
/// Extracts content from Markdown files
/// </summary>
public class MarkdownExtractor : IFileExtractor
{
    private const int ChunkSize = 1000;
    private const int ChunkOverlap = 200;

    public FileType SupportedType => FileType.Markdown;

    public bool CanExtract(string filePath)
    {
        var extension = Path.GetExtension(filePath);
        return extension.Equals(".md", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".markdown", StringComparison.OrdinalIgnoreCase);
    }

    public async Task<List<string>> ExtractChunksAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var chunks = new List<string>();
        var content = await File.ReadAllTextAsync(filePath, cancellationToken);

        if (string.IsNullOrWhiteSpace(content))
        {
            return chunks;
        }

        // For Phase 1, use simple chunking (similar to TXT)
        // Phase 2+ could split by headers (## sections)
        for (int i = 0; i < content.Length; i += ChunkSize - ChunkOverlap)
        {
            var chunkLength = Math.Min(ChunkSize, content.Length - i);
            var chunk = content.Substring(i, chunkLength).Trim();

            if (!string.IsNullOrWhiteSpace(chunk))
            {
                chunks.Add(chunk);
            }

            if (i + chunkLength >= content.Length)
            {
                break;
            }
        }

        return chunks;
    }
}
