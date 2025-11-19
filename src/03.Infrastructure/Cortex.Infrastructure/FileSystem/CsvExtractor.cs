using Cortex.Domain.Enums;
using Cortex.Domain.Interfaces;
using System.Text;

namespace Cortex.Infrastructure.FileSystem;

/// <summary>
/// Extracts content from CSV files, converting each row to natural language
/// </summary>
public class CsvExtractor : IFileExtractor
{
    public FileType SupportedType => FileType.CSV;

    public bool CanExtract(string filePath)
    {
        return Path.GetExtension(filePath).Equals(".csv", StringComparison.OrdinalIgnoreCase);
    }

    public async Task<List<string>> ExtractChunksAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var chunks = new List<string>();

        // Read all lines
        var lines = await File.ReadAllLinesAsync(filePath, cancellationToken);

        if (lines.Length == 0)
        {
            return chunks;
        }

        // First line is header
        var headers = ParseCsvLine(lines[0]);

        // Process each data row
        for (int i = 1; i < lines.Length; i++)
        {
            var values = ParseCsvLine(lines[i]);

            if (values.Length != headers.Length)
            {
                continue; // Skip malformed rows
            }

            // Convert row to natural language: "Header1: Value1, Header2: Value2"
            var rowBuilder = new StringBuilder();

            for (int j = 0; j < headers.Length; j++)
            {
                var value = values[j].Trim();

                // Skip empty values
                if (string.IsNullOrWhiteSpace(value))
                {
                    continue;
                }

                if (rowBuilder.Length > 0)
                {
                    rowBuilder.Append(". ");
                }

                rowBuilder.Append($"{headers[j]}: {value}");
            }

            var rowText = rowBuilder.ToString();

            if (!string.IsNullOrWhiteSpace(rowText))
            {
                chunks.Add(rowText);
            }
        }

        return chunks;
    }

    private string[] ParseCsvLine(string line)
    {
        var values = new List<string>();
        var currentValue = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];

            if (c == '"')
            {
                inQuotes = !inQuotes;
            }
            else if (c == ',' && !inQuotes)
            {
                values.Add(currentValue.ToString());
                currentValue.Clear();
            }
            else
            {
                currentValue.Append(c);
            }
        }

        values.Add(currentValue.ToString());
        return values.ToArray();
    }
}
