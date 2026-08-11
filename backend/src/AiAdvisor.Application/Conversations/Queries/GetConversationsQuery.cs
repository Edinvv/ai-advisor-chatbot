using AiAdvisor.Application.Conversations.Dtos;
using MediatR;

namespace AiAdvisor.Application.Conversations.Queries;

public record GetConversationsQuery : IRequest<List<ConversationDto>>;
