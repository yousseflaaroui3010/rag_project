using Cortex.Application.Services;
using Cortex.Application.UseCases;
using Cortex.Domain.Interfaces;
using Cortex.Infrastructure.AI;
using Cortex.Infrastructure.FileSystem;
using Cortex.Infrastructure.Identity;
using Cortex.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Cortex.CLI;

class Program
{
    static async Task Main(string[] args)
    {
        // Build configuration
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .Build();

        // Build host with DI
        var host = Host.CreateDefaultBuilder(args)
            .ConfigureServices((context, services) =>
            {
                // Configuration
                services.AddSingleton<IConfiguration>(configuration);

                // Infrastructure - AI Services
                var aiConfig = configuration.GetSection("AI");
                var ollamaService = new OllamaService(
                    aiConfig["Endpoint"]!,
                    aiConfig["ModelId"]!,
                    aiConfig["EmbeddingModel"]!,
                    double.Parse(aiConfig["Temperature"]!)
                );
                services.AddSingleton<ILlmService>(ollamaService);
                services.AddSingleton<IEmbeddingService>(ollamaService);

                // Infrastructure - Vector Store
                var qdrantConfig = configuration.GetSection("Qdrant");
                services.AddSingleton<IVectorStore>(sp => new QdrantVectorStore(
                    qdrantConfig["Endpoint"]!,
                    qdrantConfig["CollectionName"]!,
                    int.Parse(qdrantConfig["VectorDimension"]!)
                ));

                // Infrastructure - Identity/Permissions
                var permissionsConfig = configuration.GetSection("Permissions");
                var useWindowsAcl = permissionsConfig.GetValue<bool>("UseWindowsAcl", true);

                if (useWindowsAcl && OperatingSystem.IsWindows())
                {
                    services.AddSingleton<IPermissionProvider>(new WindowsAclPermissionProvider("users.json"));
                    Console.WriteLine("[INFO] Using Windows ACL Permission Provider");
                }
                else
                {
                    services.AddSingleton<IPermissionProvider>(new MockPermissionProvider("users.json"));
                    Console.WriteLine("[INFO] Using Mock Permission Provider (filename heuristics)");
                }

                // Infrastructure - File Extractors
                services.AddSingleton<IFileExtractor, CsvExtractor>();
                services.AddSingleton<IFileExtractor, TxtExtractor>();
                services.AddSingleton<IFileExtractor, MarkdownExtractor>();
                services.AddSingleton<IFileExtractor, PdfExtractor>();

                // Application Services
                services.AddSingleton<IRagService, RagService>();

                // Application Use Cases
                services.AddTransient<ChatWithDocumentUseCase>();
                services.AddTransient<IngestFileUseCase>();

                // Background Services - File Watcher
                var fileWatcherConfig = configuration.GetSection("FileWatcher");
                var fileWatcherEnabled = fileWatcherConfig.GetValue<bool>("Enabled", true);

                if (fileWatcherEnabled)
                {
                    var watchedPaths = fileWatcherConfig.GetSection("WatchedPaths").Get<List<string>>() ?? new List<string>();

                    // Convert relative paths to absolute and ensure directories exist
                    var absolutePaths = new List<string>();
                    foreach (var path in watchedPaths)
                    {
                        var absPath = Path.IsPathRooted(path) ? path : Path.GetFullPath(path);

                        if (!Directory.Exists(absPath))
                        {
                            try
                            {
                                Directory.CreateDirectory(absPath);
                                Console.WriteLine($"[INFO] Created watched directory: {absPath}");
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"[WARN] Could not create directory {absPath}: {ex.Message}");
                                continue;
                            }
                        }

                        absolutePaths.Add(absPath);
                    }

                    if (absolutePaths.Any())
                    {
                        services.AddSingleton(sp => new FileWatcherService(
                            sp.GetRequiredService<IRagService>(),
                            sp.GetRequiredService<ILogger<FileWatcherService>>(),
                            absolutePaths
                        ));
                        services.AddHostedService(sp => sp.GetRequiredService<FileWatcherService>());
                        Console.WriteLine($"[INFO] File Watcher enabled for {absolutePaths.Count} path(s)");
                    }
                }

                // CLI Handler
                services.AddSingleton<CortexCli>();
            })
            .Build();

        // Run CLI
        var cli = host.Services.GetRequiredService<CortexCli>();
        await cli.RunAsync();
    }
}
