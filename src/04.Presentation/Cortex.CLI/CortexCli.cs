using Cortex.Application.DTOs;
using Cortex.Application.UseCases;
using Cortex.Domain.Interfaces;

namespace Cortex.CLI;

/// <summary>
/// Main CLI interface for Cortex RAG chatbot
/// Handles user interaction, command processing, and chat loop
/// </summary>
public class CortexCli
{
    private readonly ChatWithDocumentUseCase _chatUseCase;
    private readonly IngestFileUseCase _ingestUseCase;
    private readonly IPermissionProvider _permissionProvider;
    private readonly IVectorStore _vectorStore;
    private string _currentUsername = "admin";

    public CortexCli(
        ChatWithDocumentUseCase chatUseCase,
        IngestFileUseCase ingestUseCase,
        IPermissionProvider permissionProvider,
        IVectorStore vectorStore)
    {
        _chatUseCase = chatUseCase;
        _ingestUseCase = ingestUseCase;
        _permissionProvider = permissionProvider;
        _vectorStore = vectorStore;
    }

    public async Task RunAsync()
    {
        Console.Clear();
        DisplayBanner();

        // Initialize Qdrant collection
        Console.WriteLine("🔧 Initializing vector database...");
        await _vectorStore.InitializeCollectionAsync();
        Console.WriteLine("✅ Vector database ready!\n");

        // Get current user
        var user = await _permissionProvider.GetCurrentUserAsync();
        if (user != null)
        {
            _currentUsername = user.Username;
            Console.WriteLine($"👤 Logged in as: {user.Username} ({user.Title})");
            Console.WriteLine($"🔐 Access Groups: {string.Join(", ", user.Groups)}\n");
        }

        DisplayHelp();

        // Main command loop
        while (true)
        {
            Console.Write("\n> ");
            var input = Console.ReadLine()?.Trim();

            if (string.IsNullOrWhiteSpace(input))
            {
                continue;
            }

            // Handle commands
            if (input.StartsWith("/"))
            {
                if (await HandleCommandAsync(input))
                {
                    break; // Exit requested
                }
            }
            else
            {
                // Regular chat query
                await HandleChatAsync(input);
            }
        }
    }

    private async Task<bool> HandleCommandAsync(string command)
    {
        var parts = command.Split(' ', 2);
        var cmd = parts[0].ToLowerInvariant();
        var arg = parts.Length > 1 ? parts[1] : "";

        switch (cmd)
        {
            case "/help":
                DisplayHelp();
                return false;

            case "/ingest":
                if (string.IsNullOrWhiteSpace(arg))
                {
                    Console.WriteLine("❌ Usage: /ingest <file_path>");
                }
                else
                {
                    await IngestFileAsync(arg);
                }
                return false;

            case "/user":
                if (string.IsNullOrWhiteSpace(arg))
                {
                    Console.WriteLine($"Current user: {_currentUsername}");
                }
                else
                {
                    await SwitchUserAsync(arg);
                }
                return false;

            case "/clear":
                Console.Clear();
                DisplayBanner();
                return false;

            case "/exit":
            case "/quit":
                Console.WriteLine("\n👋 Goodbye!");
                return true;

            default:
                Console.WriteLine($"❌ Unknown command: {cmd}. Type /help for available commands.");
                return false;
        }
    }

    private async Task HandleChatAsync(string query)
    {
        try
        {
            Console.WriteLine();
            var request = new ChatRequest
            {
                Query = query,
                Username = _currentUsername,
                StreamResponse = true
            };

            // Stream response
            await foreach (var chunk in _chatUseCase.ExecuteStreamAsync(request))
            {
                Console.Write(chunk);
            }

            Console.WriteLine("\n");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n❌ Error: {ex.Message}\n");
        }
    }

    private async Task IngestFileAsync(string filePath)
    {
        try
        {
            // Expand relative paths
            if (!Path.IsPathRooted(filePath))
            {
                filePath = Path.GetFullPath(filePath);
            }

            Console.WriteLine($"\n📥 Ingesting: {filePath}");
            Console.WriteLine("⏳ Processing...");

            var request = new IngestionRequest { FilePath = filePath };
            var response = await _ingestUseCase.ExecuteAsync(request);

            if (response.Success)
            {
                Console.WriteLine($"✅ Successfully ingested!");
                Console.WriteLine($"   📄 File: {response.FileName}");
                Console.WriteLine($"   📦 Chunks created: {response.ChunksCreated}");
                Console.WriteLine($"   📅 Ingestion date: {response.IngestionDate:yyyy-MM-dd HH:mm:ss}");
            }
            else
            {
                Console.WriteLine($"❌ Ingestion failed: {response.ErrorMessage}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Error during ingestion: {ex.Message}");
        }
    }

    private async Task SwitchUserAsync(string username)
    {
        var user = await _permissionProvider.GetUserByUsernameAsync(username);

        if (user == null)
        {
            Console.WriteLine($"❌ User '{username}' not found in users.json");
            return;
        }

        _currentUsername = user.Username;
        Console.WriteLine($"✅ Switched to user: {user.Username} ({user.Title})");
        Console.WriteLine($"🔐 Access Groups: {string.Join(", ", user.Groups)}");
    }

    private void DisplayBanner()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(@"
  ╔═══════════════════════════════════════╗
  ║                                       ║
  ║        🧠  C O R T E X  🧠           ║
  ║                                       ║
  ║   Enterprise RAG Chatbot (IQ 300)    ║
  ║   Powered by Phi-3 + Qdrant          ║
  ║                                       ║
  ╚═══════════════════════════════════════╝
");
        Console.ResetColor();
    }

    private void DisplayHelp()
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine(@"
📋 Available Commands:
   /help              - Show this help message
   /ingest <path>     - Ingest a document (PDF, CSV, TXT, MD)
   /user [username]   - Switch user or show current user
   /clear             - Clear screen
   /exit              - Exit Cortex

💬 Chat Mode:
   Just type your question and press Enter to chat with your documents!

📌 Tips:
   - Only documents matching your access groups will be searched
   - Use specific questions for better results
   - Source documents will be cited in responses
");
        Console.ResetColor();
    }
}
