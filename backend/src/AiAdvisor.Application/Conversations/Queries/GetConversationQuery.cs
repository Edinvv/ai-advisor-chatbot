using AiAdvisor.Application.Common.Interfaces;
using AiAdvisor.Application.Conversations.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AiAdvisor.Application.Conversations.Queries;

public record GetConversationQuery(Guid Id) : IRequest<ConversationDetailDto?>;

public class GetConversationHandler(IAppDbContext db)
    : IRequestHandler<GetConversationQuery, ConversationDetailDto?>
{
    public async Task<ConversationDetailDto?> Handle(
        GetConversationQuery request,
        CancellationToken cancellationToken)
    {
        var conversation = await db.Conversations
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (conversation is null)
            return null;

        var messages = await db.Messages
            .Where(m => m.ConversationId == request.Id && !m.IsHidden)
            .OrderBy(m => m.CreatedAt)
            .Select(m => new MessageDto(m.Id, m.Role, m.ContentJson, m.CreatedAt))
            .ToListAsync(cancellationToken);

        return new ConversationDetailDto(
            conversation.Id,
            conversation.Title,
            conversation.CreatedAt,
            conversation.UpdatedAt,
            messages);
    }
}
