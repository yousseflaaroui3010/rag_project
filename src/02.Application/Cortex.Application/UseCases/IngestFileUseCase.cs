using Cortex.Application.DTOs;
using Cortex.Domain.Interfaces;

namespace Cortex.Application.UseCases;

/// <summary>
/// Use case for ingesting documents into the system
/// </summary>
public class IngestFileUseCase
{
    private readonly IRagService _ragService;

    public IngestFileUseCase(IRagService ragService)
    {
        _ragService = ragService;
    }

    public async Task<IngestionResponse> ExecuteAsync(IngestionRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            if (!File.Exists(request.FilePath))
            {
                return new IngestionResponse
                {
                    Success = false,
                    ErrorMessage = $"File not found: {request.FilePath}"
                };
            }

            var document = await _ragService.IngestDocumentAsync(request.FilePath, cancellationToken);

            return new IngestionResponse
            {
                Success = true,
                FileName = document.FileName,
                ChunksCreated = document.ChunkCount,
                IngestionDate = document.IngestionDate
            };
        }
        catch (Exception ex)
        {
            return new IngestionResponse
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }
}
