using AiAdvisor.Application.Common.Interfaces;
using AiAdvisor.Application.SystemPrompt.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AiAdvisor.Application.SystemPrompt.Commands;

public record UpdateSystemPromptCommand(string Content) : IRequest<SystemPromptDto>;

public class UpdateSystemPromptHandler(IAppDbContext db)
    : IRequestHandler<UpdateSystemPromptCommand, SystemPromptDto>
{
    public async Task<SystemPromptDto> Handle(
        UpdateSystemPromptCommand request,
        CancellationToken cancellationToken)
    {
        var config = await db.SystemPromptConfigs
            .FirstOrDefaultAsync(s => s.Id == 1, cancellationToken);

        if (config is null)
        {
            config = new Domain.Entities.SystemPromptConfig { Id = 1 };
            db.SystemPromptConfigs.Add(config);
        }

        config.Content = request.Content;
        config.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        return new SystemPromptDto(config.Content, config.UpdatedAt);
    }
}
