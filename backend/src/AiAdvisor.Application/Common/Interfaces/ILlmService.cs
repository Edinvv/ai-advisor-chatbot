using AiAdvisor.Application.Common.Dtos;

namespace AiAdvisor.Application.Common.Interfaces;

public interface ILlmService
{
    IAsyncEnumerable<StreamChunk> StreamChatAsync(
        Guid conversationId,
        string userMessage,
        CancellationToken cancellationToken);
}
