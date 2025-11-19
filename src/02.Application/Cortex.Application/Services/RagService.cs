using Cortex.Domain.Entities;
using Cortex.Domain.Enums;
using Cortex.Domain.Interfaces;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;

namespace Cortex.Application.Services;

/// <summary>
/// Main RAG (Retrieval Augmented Generation) service implementation
/// Orchestrates document ingestion and question answering
/// </summary>
public class RagService : IRagService
{
    private readonly IVectorStore _vectorStore;
    private readonly IEmbeddingService _embeddingService;
    private readonly ILlmService _llmService;
    private readonly IPermissionProvider _permissionProvider;
    private readonly IEnumerable<IFileExtractor> _fileExtractors;
    private readonly IConversationStore? _conversationStore;
    private readonly IReranker? _reranker;

    public RagService(
        IVectorStore vectorStore,
        IEmbeddingService embeddingService,
        ILlmService llmService,
        IPermissionProvider permissionProvider,
        IEnumerable<IFileExtractor> fileExtractors,
        IConversationStore? conversationStore = null,
        IReranker? reranker = null)
    {
        _vectorStore = vectorStore;
        _embeddingService = embeddingService;
        _llmService = llmService;
        _permissionProvider = permissionProvider;
        _fileExtractors = fileExtractors;
        _conversationStore = conversationStore;
        _reranker = reranker;
    }

    public async Task<string> AskQuestionAsync(string query, User user, CancellationToken cancellationToken = default)
    {
        try
        {
            Console.WriteLine($"[DEBUG] Creating embedding for query: {query}");

            // 1. Create embedding for the query
            var queryVector = await _embeddingService.CreateEmbeddingAsync(query, cancellationToken);
            Console.WriteLine($"[DEBUG] Embedding created, dimension: {queryVector.Length}");

            // 2. Search vector store with permission filtering
            Console.WriteLine($"[DEBUG] Searching Qdrant for user groups: {string.Join(", ", user.Groups)}");
            var results = await _vectorStore.SearchAsync(queryVector, user.Groups, limit: 5, cancellationToken);
            Console.WriteLine($"[DEBUG] Found {results.Count} results from Qdrant");

            if (!results.Any())
            {
                return "I couldn't find any relevant information in the documents you have access to. Make sure you've ingested some documents first using /ingest";
            }

            // 3. Pass search results with source information to LLM
            Console.WriteLine($"[DEBUG] Sending {results.Count} results to LLM with source files");

            // 4. Generate response using LLM (now includes source filenames)
            var response = await _llmService.GenerateResponseAsync(query, results, user, cancellationToken);
            Console.WriteLine($"[DEBUG] LLM response length: {response?.Length ?? 0}");

            return response ?? "No response generated.";
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ERROR] Exception in AskQuestionAsync: {ex.Message}");
            Console.WriteLine($"[ERROR] Stack trace: {ex.StackTrace}");
            throw;
        }
    }

    public async IAsyncEnumerable<string> AskQuestionStreamAsync(string query, User user, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        // 1. Create embedding for the query
        var queryVector = await _embeddingService.CreateEmbeddingAsync(query, cancellationToken);

        // 2. Search vector store with permission filtering
        var results = await _vectorStore.SearchAsync(queryVector, user.Groups, limit: 5, cancellationToken);

        if (!results.Any())
        {
            yield return "I couldn't find any relevant information in the documents you have access to.";
            yield break;
        }

        // 3. Stream response from LLM with source information
        await foreach (var chunk in _llmService.StreamResponseAsync(query, results, user, cancellationToken))
        {
            yield return chunk;
        }
    }

    public async Task<Document> IngestDocumentAsync(string filePath, CancellationToken cancellationToken = default)
    {
        try
        {
            Console.WriteLine($"[DEBUG] Starting ingestion for: {filePath}");

            // 1. Validate file exists
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"File not found: {filePath}");
            }

            // 2. Calculate file hash for deduplication
            var fileHash = CalculateFileHash(filePath);
            Console.WriteLine($"[DEBUG] File hash: {fileHash}");

            // 3. Check if document already exists
            var alreadyExists = await _vectorStore.DocumentExistsByHashAsync(fileHash, cancellationToken);
            if (alreadyExists)
            {
                Console.WriteLine($"[INFO] Document already ingested (hash: {fileHash}). Skipping re-ingestion.");
                return new Document
                {
                    FileName = Path.GetFileName(filePath),
                    FilePath = filePath,
                    FileHash = fileHash,
                    FileType = DetermineFileType(filePath),
                    AllowedGroups = new List<string>(),
                    ChunkCount = 0,
                    IngestionDate = DateTime.UtcNow
                };
            }

            // 4. Get appropriate file extractor
            var extractor = _fileExtractors.FirstOrDefault(e => e.CanExtract(filePath));
            if (extractor == null)
            {
                throw new NotSupportedException($"No extractor found for file: {filePath}");
            }
            Console.WriteLine($"[DEBUG] Using extractor: {extractor.GetType().Name}");

            // 5. Extract chunks from file
            var chunks = await extractor.ExtractChunksAsync(filePath, cancellationToken);
            Console.WriteLine($"[DEBUG] Extracted {chunks.Count} chunks");

            if (!chunks.Any())
            {
                throw new InvalidOperationException($"No content extracted from file: {filePath}");
            }

            // 6. Get file permissions
            var allowedGroups = await _permissionProvider.GetFilePermissionsAsync(filePath, cancellationToken);
            Console.WriteLine($"[DEBUG] Allowed groups: {string.Join(", ", allowedGroups)}");

            // 7. Create embeddings for all chunks
            Console.WriteLine($"[DEBUG] Creating embeddings for {chunks.Count} chunks...");
            var embeddings = await _embeddingService.CreateEmbeddingsAsync(chunks, cancellationToken);
            Console.WriteLine($"[DEBUG] Embeddings created successfully");

            // 8. Prepare payloads with metadata
            var payloads = chunks.Select((chunk, index) => new Dictionary<string, object>
            {
                ["content"] = chunk,
                ["source_file"] = Path.GetFileName(filePath),
                ["file_path"] = filePath,
                ["file_hash"] = fileHash,
                ["allowed_groups"] = allowedGroups,
                ["chunk_index"] = index,
                ["ingestion_date"] = DateTime.UtcNow
            }).ToList();

            // 9. Store vectors in Qdrant
            Console.WriteLine($"[DEBUG] Storing vectors in Qdrant...");
            await _vectorStore.StoreVectorsAsync(embeddings, payloads, cancellationToken);
            Console.WriteLine($"[DEBUG] Vectors stored successfully");

            // 10. Return document entity
            return new Document
            {
                FileName = Path.GetFileName(filePath),
                FilePath = filePath,
                FileHash = fileHash,
                FileType = DetermineFileType(filePath),
                AllowedGroups = allowedGroups,
                ChunkCount = chunks.Count,
                IngestionDate = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ERROR] Exception in IngestDocumentAsync: {ex.Message}");
            Console.WriteLine($"[ERROR] Stack trace: {ex.StackTrace}");
            throw;
        }
    }

    private string CalculateFileHash(string filePath)
    {
        using var md5 = MD5.Create();
        using var stream = File.OpenRead(filePath);
        var hash = md5.ComputeHash(stream);
        return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
    }

    private FileType DetermineFileType(string filePath)
    {
        var extension = Path.GetExtension(filePath).ToLowerInvariant();
        return extension switch
        {
            ".pdf" => FileType.PDF,
            ".csv" => FileType.CSV,
            ".txt" => FileType.TXT,
            ".md" => FileType.Markdown,
            _ => throw new NotSupportedException($"Unsupported file type: {extension}")
        };
    }

    // Phase 3: Conversation-aware query methods

    public async Task<ChatMessage> AskQuestionWithContextAsync(
        string query,
        User user,
        Guid? conversationId = null,
        CancellationToken cancellationToken = default)
    {
        if (_conversationStore == null)
        {
            throw new InvalidOperationException("Conversation store is not configured. Enable Phase 3 features in configuration.");
        }

        // 1. Get or create conversation
        Conversation? conversation;
        if (conversationId.HasValue)
        {
            conversation = await _conversationStore.GetConversationAsync(conversationId.Value, cancellationToken);
            if (conversation == null)
            {
                throw new InvalidOperationException($"Conversation {conversationId} not found");
            }
        }
        else
        {
            conversation = await _conversationStore.CreateConversationAsync(user.Username, query, cancellationToken);
        }

        // 2. Build conversation context from previous messages
        var conversationContext = conversation.Messages
            .TakeLast(5) // Last 5 messages for context
            .Select(m => $"User: {m.Query}\nAssistant: {m.Response}")
            .ToList();

        // 3. Create embedding for the query
        var queryVector = await _embeddingService.CreateEmbeddingAsync(query, cancellationToken);

        // 4. Search vector store with permission filtering
        var results = await _vectorStore.SearchAsync(queryVector, user.Groups, limit: 5, cancellationToken);

        if (!results.Any())
        {
            var emptyMessage = new ChatMessage
            {
                ConversationId = conversation.Id,
                Username = user.Username,
                Query = query,
                Response = "I couldn't find any relevant information in the documents you have access to.",
                Timestamp = DateTime.UtcNow,
                ConversationContext = conversationContext
            };

            await _conversationStore.AddMessageAsync(conversation.Id, emptyMessage, cancellationToken);
            return emptyMessage;
        }

        // 5. Apply ML.NET reranking if available
        if (_reranker != null)
        {
            results = await _reranker.RerankAsync(query, results, cancellationToken);
        }

        // 6. Generate response using LLM
        var response = await _llmService.GenerateResponseAsync(query, results, user, cancellationToken);

        // 7. Get confidence score if ML.NET is available
        float? confidenceScore = null;
        if (_reranker != null && results.Any())
        {
            confidenceScore = await _reranker.GetConfidenceScoreAsync(query, results.First().Content, cancellationToken);
        }

        // 8. Create chat message with full metadata
        var chatMessage = new ChatMessage
        {
            ConversationId = conversation.Id,
            Username = user.Username,
            Query = query,
            Response = response ?? "No response generated.",
            Timestamp = DateTime.UtcNow,
            SourceDocuments = results.Select(r => r.SourceFile).Distinct().ToList(),
            SourceChunks = results.Select(r => new SourceChunk
            {
                Content = r.Content,
                SourceFile = r.SourceFile,
                RelevanceScore = r.Score,
                ChunkIndex = (int)(r.Metadata.GetValueOrDefault("chunk_index") ?? 0),
                IngestionDate = r.Metadata.ContainsKey("ingestion_date")
                    ? (DateTime)r.Metadata["ingestion_date"]
                    : DateTime.MinValue
            }).ToList(),
            ConfidenceScore = confidenceScore,
            ConversationContext = conversationContext
        };

        // 9. Store message in conversation
        await _conversationStore.AddMessageAsync(conversation.Id, chatMessage, cancellationToken);

        return chatMessage;
    }

    public async IAsyncEnumerable<string> AskQuestionWithContextStreamAsync(
        string query,
        User user,
        Guid conversationId,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (_conversationStore == null)
        {
            yield return "Conversation store is not configured.";
            yield break;
        }

        // 1. Get conversation
        var conversation = await _conversationStore.GetConversationAsync(conversationId, cancellationToken);
        if (conversation == null)
        {
            yield return $"Conversation {conversationId} not found.";
            yield break;
        }

        // 2. Create embedding and search
        var queryVector = await _embeddingService.CreateEmbeddingAsync(query, cancellationToken);
        var results = await _vectorStore.SearchAsync(queryVector, user.Groups, limit: 5, cancellationToken);

        if (!results.Any())
        {
            yield return "I couldn't find any relevant information in the documents you have access to.";
            yield break;
        }

        // 3. Apply reranking if available
        if (_reranker != null)
        {
            results = await _reranker.RerankAsync(query, results, cancellationToken);
        }

        // 4. Stream response
        var responseBuilder = new StringBuilder();
        await foreach (var chunk in _llmService.StreamResponseAsync(query, results, user, cancellationToken))
        {
            responseBuilder.Append(chunk);
            yield return chunk;
        }

        // 5. Store complete message after streaming
        var chatMessage = new ChatMessage
        {
            ConversationId = conversationId,
            Username = user.Username,
            Query = query,
            Response = responseBuilder.ToString(),
            Timestamp = DateTime.UtcNow,
            SourceDocuments = results.Select(r => r.SourceFile).Distinct().ToList(),
            SourceChunks = results.Select(r => new SourceChunk
            {
                Content = r.Content,
                SourceFile = r.SourceFile,
                RelevanceScore = r.Score
            }).ToList()
        };

        await _conversationStore.AddMessageAsync(conversationId, chatMessage, cancellationToken);
    }
}
