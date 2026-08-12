using AiAdvisor.Application.Common.Interfaces;
using AiAdvisor.Application.SystemPrompt.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AiAdvisor.Application.SystemPrompt.Queries;

public record GetSystemPromptQuery : IRequest<SystemPromptDto>;

public class GetSystemPromptHandler(IAppDbContext db)
    : IRequestHandler<GetSystemPromptQuery, SystemPromptDto>
{
    public async Task<SystemPromptDto> Handle(
        GetSystemPromptQuery request,
        CancellationToken cancellationToken)
    {
        var config = await db.SystemPromptConfigs
            .FirstOrDefaultAsync(s => s.Id == 1, cancellationToken);

        return new SystemPromptDto(
            config?.Content ?? string.Empty,
            config?.UpdatedAt ?? DateTime.UtcNow);
    }
}
