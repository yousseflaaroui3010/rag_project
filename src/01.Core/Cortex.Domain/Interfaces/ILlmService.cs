using Cortex.Domain.Entities;

namespace Cortex.Domain.Interfaces;

/// <summary>
/// Interface for Large Language Model operations
/// </summary>
public interface ILlmService
{
    Task<string> GenerateResponseAsync(
        string userQuery,
        List<SearchResult> contextResults,
        User user,
        CancellationToken cancellationToken = default);

    IAsyncEnumerable<string> StreamResponseAsync(
        string userQuery,
        List<SearchResult> contextResults,
        User user,
        CancellationToken cancellationToken = default);
}
