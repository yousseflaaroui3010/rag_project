using Cortex.Domain.Interfaces;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Cortex.Infrastructure.FileSystem;

/// <summary>
/// Background service that watches directories for file changes and automatically ingests them
/// Implements retry logic for locked files and debouncing for rapid changes
/// </summary>
public class FileWatcherService : BackgroundService, IFileWatcherService
{
    private readonly IRagService _ragService;
    private readonly ILogger<FileWatcherService> _logger;
    private readonly List<string> _watchedPaths;
    private readonly List<FileSystemWatcher> _watchers = new();
    private readonly HashSet<string> _processingFiles = new();
    private readonly Dictionary<string, DateTime> _fileEvents = new();
    private readonly TimeSpan _debounceDelay = TimeSpan.FromSeconds(2);
    private readonly object _lock = new();

    // Retry settings
    private const int MaxRetries = 3;
    private const int RetryDelayMs = 1000;

    // Supported file extensions
    private readonly string[] _supportedExtensions = { ".pdf", ".csv", ".txt", ".md" };

    public FileWatcherService(
        IRagService ragService,
        ILogger<FileWatcherService> logger,
        List<string> watchedPaths)
    {
        _ragService = ragService;
        _logger = logger;
        _watchedPaths = watchedPaths;
    }

    public Task StartWatchingAsync(CancellationToken cancellationToken = default)
    {
        foreach (var path in _watchedPaths)
        {
            if (!Directory.Exists(path))
            {
                _logger.LogWarning("Watched directory does not exist: {Path}", path);
                continue;
            }

            var watcher = new FileSystemWatcher(path)
            {
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.CreationTime,
                IncludeSubdirectories = true,
                EnableRaisingEvents = true
            };

            // Set filters for supported extensions
            foreach (var ext in _supportedExtensions)
            {
                watcher.Filters.Add($"*{ext}");
            }

            // Subscribe to events
            watcher.Created += OnFileChanged;
            watcher.Changed += OnFileChanged;
            watcher.Renamed += OnFileRenamed;

            _watchers.Add(watcher);
            _logger.LogInformation("Started watching directory: {Path}", path);
        }

        return Task.CompletedTask;
    }

    public Task StopWatchingAsync()
    {
        foreach (var watcher in _watchers)
        {
            watcher.EnableRaisingEvents = false;
            watcher.Dispose();
        }
        _watchers.Clear();
        _logger.LogInformation("Stopped watching all directories");
        return Task.CompletedTask;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await StartWatchingAsync(stoppingToken);

        // Process debounced file events
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(500, stoppingToken);
            await ProcessPendingFilesAsync(stoppingToken);
        }

        await StopWatchingAsync();
    }

    private void OnFileChanged(object sender, FileSystemEventArgs e)
    {
        if (!IsSupportedFile(e.FullPath))
        {
            return;
        }

        lock (_lock)
        {
            _fileEvents[e.FullPath] = DateTime.UtcNow;
        }

        _logger.LogDebug("File event detected: {EventType} - {FilePath}", e.ChangeType, e.FullPath);
    }

    private void OnFileRenamed(object sender, RenamedEventArgs e)
    {
        if (!IsSupportedFile(e.FullPath))
        {
            return;
        }

        lock (_lock)
        {
            _fileEvents[e.FullPath] = DateTime.UtcNow;
        }

        _logger.LogDebug("File renamed: {OldPath} -> {NewPath}", e.OldFullPath, e.FullPath);
    }

    private async Task ProcessPendingFilesAsync(CancellationToken cancellationToken)
    {
        List<string> filesToProcess;

        lock (_lock)
        {
            var now = DateTime.UtcNow;
            filesToProcess = _fileEvents
                .Where(kvp => now - kvp.Value >= _debounceDelay)
                .Where(kvp => !_processingFiles.Contains(kvp.Key))
                .Select(kvp => kvp.Key)
                .ToList();

            // Remove processed events and mark as processing
            foreach (var file in filesToProcess)
            {
                _fileEvents.Remove(file);
                _processingFiles.Add(file);
            }
        }

        foreach (var filePath in filesToProcess)
        {
            try
            {
                await IngestFileWithRetryAsync(filePath, cancellationToken);
            }
            finally
            {
                lock (_lock)
                {
                    _processingFiles.Remove(filePath);
                }
            }
        }
    }

    private async Task IngestFileWithRetryAsync(string filePath, CancellationToken cancellationToken)
    {
        for (int attempt = 1; attempt <= MaxRetries; attempt++)
        {
            try
            {
                _logger.LogInformation("Auto-ingesting file (attempt {Attempt}/{MaxRetries}): {FilePath}",
                    attempt, MaxRetries, filePath);

                var document = await _ragService.IngestDocumentAsync(filePath, cancellationToken);

                if (document.ChunkCount > 0)
                {
                    _logger.LogInformation("Successfully ingested: {FileName} ({ChunkCount} chunks)",
                        document.FileName, document.ChunkCount);
                }
                else
                {
                    _logger.LogInformation("File already exists, skipped: {FileName}", document.FileName);
                }

                return; // Success - exit retry loop
            }
            catch (IOException ex) when (attempt < MaxRetries)
            {
                // File might be locked - retry after delay
                _logger.LogWarning("File locked, retrying in {DelayMs}ms: {FilePath} - {Message}",
                    RetryDelayMs, filePath, ex.Message);
                await Task.Delay(RetryDelayMs, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to ingest file: {FilePath}", filePath);
                break; // Non-retryable error - exit retry loop
            }
        }

        _logger.LogError("Failed to ingest file after {MaxRetries} attempts: {FilePath}", MaxRetries, filePath);
    }

    private bool IsSupportedFile(string filePath)
    {
        var extension = Path.GetExtension(filePath).ToLowerInvariant();
        return _supportedExtensions.Contains(extension);
    }

    public override void Dispose()
    {
        foreach (var watcher in _watchers)
        {
            watcher.Dispose();
        }
        base.Dispose();
    }
}
