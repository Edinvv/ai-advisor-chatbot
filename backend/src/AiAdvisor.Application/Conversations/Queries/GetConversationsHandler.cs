using AiAdvisor.Application.Common.Interfaces;
using AiAdvisor.Application.Conversations.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AiAdvisor.Application.Conversations.Queries;

public class GetConversationsHandler(IAppDbContext db)
    : IRequestHandler<GetConversationsQuery, List<ConversationDto>>
{
    public async Task<List<ConversationDto>> Handle(
        GetConversationsQuery request,
        CancellationToken cancellationToken)
    {
        return await db.Conversations
            .OrderByDescending(c => c.UpdatedAt)
            .Select(c => new ConversationDto(c.Id, c.Title, c.CreatedAt, c.UpdatedAt))
            .ToListAsync(cancellationToken);
    }
}
