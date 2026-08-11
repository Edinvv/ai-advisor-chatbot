using AiAdvisor.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AiAdvisor.Application.Conversations.Commands;

public record DeleteConversationCommand(Guid Id) : IRequest<bool>;

public class DeleteConversationHandler(IAppDbContext db)
    : IRequestHandler<DeleteConversationCommand, bool>
{
    public async Task<bool> Handle(
        DeleteConversationCommand request,
        CancellationToken cancellationToken)
    {
        var conversation = await db.Conversations
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (conversation is null)
            return false;

        db.Conversations.Remove(conversation);
        await db.SaveChangesAsync(cancellationToken);

        return true;
    }
}
