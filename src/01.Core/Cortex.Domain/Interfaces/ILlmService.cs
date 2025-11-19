namespace Cortex.Domain.Interfaces;

/// <summary>
/// Interface for Large Language Model operations
/// </summary>
public interface ILlmService
{
    Task<string> GenerateResponseAsync(
        string userQuery,
        List<string> contextChunks,
        CancellationToken cancellationToken = default);

    IAsyncEnumerable<string> StreamResponseAsync(
        string userQuery,
        List<string> contextChunks,
        CancellationToken cancellationToken = default);
}
