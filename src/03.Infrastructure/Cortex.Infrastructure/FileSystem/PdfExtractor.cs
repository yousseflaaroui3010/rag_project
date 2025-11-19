using Cortex.Domain.Enums;
using Cortex.Domain.Interfaces;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace Cortex.Infrastructure.FileSystem;

/// <summary>
/// Extracts content from PDF files using PdfPig library
/// Processes PDF documents page by page and chunks the extracted text
/// </summary>
public class PdfExtractor : IFileExtractor
{
    private const int ChunkSize = 1000;
    private const int ChunkOverlap = 200;

    public FileType SupportedType => FileType.PDF;

    public bool CanExtract(string filePath)
    {
        return Path.GetExtension(filePath).Equals(".pdf", StringComparison.OrdinalIgnoreCase);
    }

    public async Task<List<string>> ExtractChunksAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var chunks = new List<string>();

        try
        {
            // Run synchronous PDF extraction in a task to make it async-compatible
            await Task.Run(() =>
            {
                using var document = PdfDocument.Open(filePath);
                var fullText = ExtractTextFromAllPages(document);

                // Split into chunks with overlap
                chunks.AddRange(ChunkText(fullText));
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to extract PDF content from {filePath}: {ex.Message}", ex);
        }

        return chunks;
    }

    private static string ExtractTextFromAllPages(PdfDocument document)
    {
        var allText = new List<string>();

        foreach (Page page in document.GetPages())
        {
            var pageText = page.Text;
            if (!string.IsNullOrWhiteSpace(pageText))
            {
                allText.Add(pageText.Trim());
            }
        }

        return string.Join("\n\n", allText);
    }

    private static List<string> ChunkText(string text)
    {
        var chunks = new List<string>();

        if (string.IsNullOrWhiteSpace(text))
        {
            return chunks;
        }

        var position = 0;
        while (position < text.Length)
        {
            var chunkLength = Math.Min(ChunkSize, text.Length - position);
            var chunk = text.Substring(position, chunkLength);

            // Clean up the chunk
            chunk = chunk.Trim();
            if (!string.IsNullOrWhiteSpace(chunk))
            {
                chunks.Add(chunk);
            }

            // Move forward by ChunkSize - ChunkOverlap for the next chunk
            position += ChunkSize - ChunkOverlap;
        }

        return chunks;
    }
}
