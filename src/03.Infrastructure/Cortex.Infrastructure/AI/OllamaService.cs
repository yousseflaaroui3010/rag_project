using Cortex.Domain.Interfaces;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cortex.Infrastructure.AI;

/// <summary>
/// Service for interacting with Ollama LLM
/// Handles both chat completion and embeddings
/// </summary>
public class OllamaService : ILlmService, IEmbeddingService
{
    private readonly HttpClient _httpClient;
    private readonly string _modelId;
    private readonly string _embeddingModel;
    private readonly double _temperature;

    // Cortex persona: IQ 300, Dry Humor, ADHD-friendly formatting
    private const string SystemPromptTemplate = @"You are **Cortex**, an internal knowledge assistant with an IQ of 300.

**Your Style:**
- **Direct & Concise**: Get to the point. No fluff.
- **ADHD-Friendly**: Use **bold**, bullets, and short paragraphs.
- **Dry Humor**: Occasional wit, but never at the expense of clarity.
- **Source-Aware**: Always cite which document you're pulling from.

**Your Rules:**
1. Answer ONLY using the provided context documents.
2. If the answer isn't in the context, say: ""I don't have that information in the documents you can access.""
3. Format responses with bullets and bold for key points.
4. Be precise. No corporate speak.
5. **CRITICAL PRIVACY RULE**: If the context contains salary/personal data about multiple people, ONLY share information about {USER_FULLNAME} (username: {USERNAME}). Do NOT reveal other employees' sensitive information unless the user has HR/Admin/Manager permissions.";

    public int EmbeddingDimensions => 768; // phi3 embedding dimension

    public OllamaService(string endpoint, string modelId, string embeddingModel = "nomic-embed-text", double temperature = 0.4)
    {
        _httpClient = new HttpClient { BaseAddress = new Uri(endpoint) };
        _modelId = modelId;
        _embeddingModel = embeddingModel;
        _temperature = temperature;
    }

    public async Task<string> GenerateResponseAsync(
        string userQuery,
        List<SearchResult> contextResults,
        Domain.Entities.User user,
        CancellationToken cancellationToken = default)
    {
        var systemPrompt = SystemPromptTemplate
            .Replace("{USER_FULLNAME}", user.FullName)
            .Replace("{USERNAME}", user.Username);

        var context = string.Join("\n\n---\n\n", contextResults.Select(r =>
            $"[Source: {r.SourceFile}]\n{r.Content}"));

        var userPermissions = string.Join(", ", user.Groups);

        var prompt = $@"{systemPrompt}

**Current User:** {user.FullName} ({user.Username})
**User Permissions:** {userPermissions}

**Context Documents:**
{context}

**User Question:**
{userQuery}

**Your Response:**";

        var request = new
        {
            model = _modelId,
            prompt = prompt,
            stream = false,
            options = new
            {
                temperature = _temperature,
                top_p = 0.9
            }
        };

        var response = await _httpClient.PostAsJsonAsync("/api/generate", request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<OllamaGenerateResponse>(cancellationToken);
        return result?.Response ?? "No response generated.";
    }

    public async IAsyncEnumerable<string> StreamResponseAsync(
        string userQuery,
        List<SearchResult> contextResults,
        Domain.Entities.User user,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var systemPrompt = SystemPromptTemplate
            .Replace("{USER_FULLNAME}", user.FullName)
            .Replace("{USERNAME}", user.Username);

        var context = string.Join("\n\n---\n\n", contextResults.Select(r =>
            $"[Source: {r.SourceFile}]\n{r.Content}"));

        var userPermissions = string.Join(", ", user.Groups);

        var prompt = $@"{systemPrompt}

**Current User:** {user.FullName} ({user.Username})
**User Permissions:** {userPermissions}

**Context Documents:**
{context}

**User Question:**
{userQuery}

**Your Response:**";

        var request = new
        {
            model = _modelId,
            prompt = prompt,
            stream = true,
            options = new
            {
                temperature = _temperature,
                top_p = 0.9
            }
        };

        var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/generate")
        {
            Content = JsonContent.Create(request)
        };

        using var response = await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);

        while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync();
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var chunk = JsonSerializer.Deserialize<OllamaStreamResponse>(line);
            if (chunk?.Response != null)
            {
                yield return chunk.Response;
            }

            if (chunk?.Done == true)
            {
                break;
            }
        }
    }

    public async Task<float[]> CreateEmbeddingAsync(string text, CancellationToken cancellationToken = default)
    {
        var request = new
        {
            model = _embeddingModel,
            prompt = text
        };

        var response = await _httpClient.PostAsJsonAsync("/api/embeddings", request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<OllamaEmbeddingResponse>(cancellationToken);
        return result?.Embedding?.ToArray() ?? Array.Empty<float>();
    }

    public async Task<List<float[]>> CreateEmbeddingsAsync(List<string> texts, CancellationToken cancellationToken = default)
    {
        var embeddings = new List<float[]>();

        foreach (var text in texts)
        {
            var embedding = await CreateEmbeddingAsync(text, cancellationToken);
            embeddings.Add(embedding);
        }

        return embeddings;
    }

    // Response models
    private class OllamaGenerateResponse
    {
        [JsonPropertyName("response")]
        public string? Response { get; set; }
    }

    private class OllamaStreamResponse
    {
        [JsonPropertyName("response")]
        public string? Response { get; set; }

        [JsonPropertyName("done")]
        public bool Done { get; set; }
    }

    private class OllamaEmbeddingResponse
    {
        [JsonPropertyName("embedding")]
        public List<float>? Embedding { get; set; }
    }
}
