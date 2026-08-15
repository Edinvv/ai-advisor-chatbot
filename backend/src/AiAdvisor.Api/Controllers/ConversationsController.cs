using System.Text.Json;
using AiAdvisor.Api.Dtos;
using AiAdvisor.Application.Common.Interfaces;
using AiAdvisor.Application.Conversations.Commands;
using AiAdvisor.Application.Conversations.Queries;
using AiAdvisor.Application.Conversations.Dtos;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace AiAdvisor.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ConversationsController(IMediator mediator, ILlmService llmService) : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    // ── CRUD ──────────────────────────────────────────────────────────────────

    [HttpPost]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new CreateConversationCommand(), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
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

    // ── Trip plan ─────────────────────────────────────────────────────────────

    [HttpGet("{id:guid}/trip-plan")]
    public async Task<IActionResult> GetTripPlan(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetTripPlanQuery(id), cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    // ── Chat (SSE) ────────────────────────────────────────────────────────────

    [HttpPost("{id:guid}/messages")]
    public async Task SendMessage(
        Guid id,
        [FromBody] SendMessageRequest request,
        CancellationToken cancellationToken)
    {
        // Check existence before touching the stream — once we write headers
        // we can no longer change the status code.
        var conversation = await mediator.Send(new GetConversationQuery(id), cancellationToken);
        if (conversation is null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        Response.Headers["Content-Type"] = "text/event-stream";
        Response.Headers["Cache-Control"] = "no-cache";
        Response.Headers["X-Accel-Buffering"] = "no"; // tell nginx: don't buffer SSE

        await foreach (var chunk in llmService.StreamChatAsync(id, request.Message, cancellationToken))
        {
            var line = $"data: {JsonSerializer.Serialize(chunk, JsonOptions)}\n\n";
            await Response.WriteAsync(line, cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }
    }
}
