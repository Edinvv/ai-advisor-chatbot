using AiAdvisor.Application.Conversations.Commands;
using AiAdvisor.Application.Conversations.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;


namespace AiAdvisor.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ConversationsController(IMediator mediator) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new CreateConversationCommand(), cancellationToken);
        return CreatedAtAction(nameof(Create), new { id = result.Id }, result);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetConversationsQuery(), cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetConversationQuery(id), cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await mediator.Send(new DeleteConversationCommand(id), cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
