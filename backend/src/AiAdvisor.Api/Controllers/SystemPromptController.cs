using AiAdvisor.Application.SystemPrompt.Commands;
using AiAdvisor.Application.SystemPrompt.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace AiAdvisor.Api.Controllers;

[ApiController]
[Route("api/system-prompt")]
public class SystemPromptController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetSystemPromptQuery(), cancellationToken);
        return Ok(result);
    }

    [HttpPut]
    public async Task<IActionResult> Update(
        [FromBody] UpdateSystemPromptRequest request,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new UpdateSystemPromptCommand(request.Content), cancellationToken);
        return Ok(result);
    }
}

public record UpdateSystemPromptRequest(string Content);
