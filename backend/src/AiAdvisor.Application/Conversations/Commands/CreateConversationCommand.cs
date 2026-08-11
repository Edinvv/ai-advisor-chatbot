using AiAdvisor.Application.Common.Interfaces;
using AiAdvisor.Application.Conversations.Dtos;
using AiAdvisor.Domain.Entities;
using MediatR;

namespace AiAdvisor.Application.Conversations.Commands;

public record CreateConversationCommand : IRequest<ConversationDto>;

public class CreateConversationHandler(IAppDbContext db)
    : IRequestHandler<CreateConversationCommand, ConversationDto>
{
    public async Task<ConversationDto> Handle(
        CreateConversationCommand request,
        CancellationToken cancellationToken)
    {
        var conversation = new Conversation
        {
            Id = Guid.NewGuid(),
            Title = "New conversation",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.Conversations.Add(conversation);
        await db.SaveChangesAsync(cancellationToken);

        return new ConversationDto(
            conversation.Id,
            conversation.Title,
            conversation.CreatedAt,
            conversation.UpdatedAt);
    }
}
