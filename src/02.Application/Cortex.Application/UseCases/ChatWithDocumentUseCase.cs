using Cortex.Application.DTOs;
using Cortex.Domain.Interfaces;

namespace Cortex.Application.UseCases;

/// <summary>
/// Use case for chatting with documents using RAG
/// </summary>
public class ChatWithDocumentUseCase
{
    private readonly IRagService _ragService;
    private readonly IPermissionProvider _permissionProvider;

    public ChatWithDocumentUseCase(IRagService ragService, IPermissionProvider permissionProvider)
    {
        _ragService = ragService;
        _permissionProvider = permissionProvider;
    }

    public async Task<ChatResponse> ExecuteAsync(ChatRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            // Get user by username
            var user = await _permissionProvider.GetUserByUsernameAsync(request.Username, cancellationToken);

            if (user == null)
            {
                return new ChatResponse
                {
                    Success = false,
                    ErrorMessage = $"User '{request.Username}' not found"
                };
            }

            // Ask question using RAG service
            var answer = await _ragService.AskQuestionAsync(request.Query, user, cancellationToken);

            return new ChatResponse
            {
                Answer = answer,
                Success = true
            };
        }
        catch (Exception ex)
        {
            return new ChatResponse
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }

    public async IAsyncEnumerable<string> ExecuteStreamAsync(ChatRequest request)
    {
        var user = await _permissionProvider.GetUserByUsernameAsync(request.Username);

        if (user == null)
        {
            yield return $"Error: User '{request.Username}' not found";
            yield break;
        }

        await foreach (var chunk in _ragService.AskQuestionStreamAsync(request.Query, user))
        {
            yield return chunk;
        }
    }
}
