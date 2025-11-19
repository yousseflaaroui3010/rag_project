namespace Cortex.Domain.Interfaces;

/// <summary>
/// Interface for file system monitoring service
/// Watches directories for file changes and triggers automatic ingestion
/// </summary>
public interface IFileWatcherService
{
    Task StartWatchingAsync(CancellationToken cancellationToken = default);
    Task StopWatchingAsync();
}
