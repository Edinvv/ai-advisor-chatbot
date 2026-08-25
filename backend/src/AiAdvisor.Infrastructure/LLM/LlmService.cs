using System.ClientModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using AiAdvisor.Application.Common.Dtos;
using AiAdvisor.Application.Common.Interfaces;
using AiAdvisor.Domain.Entities;
using AiAdvisor.Infrastructure.LLM.Tools;
using Microsoft.EntityFrameworkCore;
using OpenAI;
using OpenAI.Chat;

namespace AiAdvisor.Infrastructure.LLM;

public sealed class LlmService : ILlmService
{
    private readonly IAppDbContext _db;
    private readonly ChatClient _chatClient;
    private readonly ChatClient _summaryClient;
    private readonly WeatherTool _weather;
    private readonly ExchangeRateTool _exchangeRate;
    private readonly VisaTool _visa;
    private readonly TripPlanTool _tripPlan;

    public LlmService(LlmSettings settings, IAppDbContext db, WeatherTool weather, ExchangeRateTool exchangeRate, VisaTool visa, TripPlanTool tripPlan)
    {
        _db = db;
        _weather = weather;
        _exchangeRate = exchangeRate;
        _visa = visa;
        _tripPlan = tripPlan;
        var openAiClient = new OpenAIClient(
            new ApiKeyCredential(settings.ApiKey),
            new OpenAIClientOptions { Endpoint = new Uri(settings.BaseUrl) });
        _chatClient = openAiClient.GetChatClient(settings.ChatModel);
        _summaryClient = openAiClient.GetChatClient(settings.SummaryModel);
    }

    public async IAsyncEnumerable<StreamChunk> StreamChatAsync(
        Guid conversationId,
        string userMessage,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        // ── 1. Load system prompt ────────────────────────────────────────────
        var systemPrompt = await _db.SystemPromptConfigs
            .Where(s => s.Id == 1)
            .Select(s => s.Content)
            .FirstOrDefaultAsync(cancellationToken)
            ?? "You are a helpful travel advisor.";

        // ── 2. Load conversation history from DB ─────────────────────────────
        var history = await _db.Messages
            .Where(m => m.ConversationId == conversationId)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(cancellationToken);

        // ── 2b. Summarize if history is getting long ──────────────────────────
        var existingSummary = await _db.ConversationSummaries
            .FirstOrDefaultAsync(s => s.ConversationId == conversationId, cancellationToken);

        var previousSummaries = await _db.ConversationSummaries
            .Where(s => s.ConversationId != conversationId)
            .OrderByDescending(s => s.GeneratedAt)
            .Take(3)
            .ToListAsync(cancellationToken);

        var visibleCount = history.Count(m => m.Role is "user" or "assistant");
        if (visibleCount > 20)
        {
            // Summarize everything except the 10 most recent messages
            var toSummarize = history.Take(history.Count - 10).ToList();
            var summaryText = await SummarizeAsync(toSummarize, cancellationToken);

            if (existingSummary is null)
            {
                existingSummary = new ConversationSummary
                {
                    Id = Guid.NewGuid(),
                    ConversationId = conversationId,
                    Text = summaryText,
                    GeneratedAt = DateTime.UtcNow,
                };
                _db.ConversationSummaries.Add(existingSummary);
            }
            else
            {
                existingSummary.Text = summaryText;
                existingSummary.GeneratedAt = DateTime.UtcNow;
            }
            await _db.SaveChangesAsync(cancellationToken);
        }

        // ── 3. Save the new user message to DB ───────────────────────────────
        await PersistMessageAsync(
            conversationId, "user",
            JsonSerializer.Serialize(new { role = "user", text = userMessage }),
            isHidden: false,
            cancellationToken);

        // ── 3b. Auto-title on first message ──────────────────────────────────
        if (history.Count == 0)
        {
            var conv = await _db.Conversations
                .FirstOrDefaultAsync(c => c.Id == conversationId, cancellationToken);
            if (conv is not null)
            {
                conv.Title = userMessage.Length <= 50
                    ? userMessage
                    : userMessage[..50].TrimEnd() + "…";
                await _db.SaveChangesAsync(cancellationToken);
            }
        }

        // ── 4. Build the message list sent to OpenRouter ─────────────────────
        var messages = new List<ChatMessage>
        {
            ChatMessage.CreateSystemMessage(systemPrompt)
        };

        if (previousSummaries.Count > 0)
        {
            var combined = string.Join("\n\n", previousSummaries.Select(s => $"- {s.Text}"));
            messages.Add(ChatMessage.CreateSystemMessage(
                $"[Summaries from previous conversations with this traveler:\n{combined}]"));
        }

        if (existingSummary is not null)
        {
            // Prepend summary so Claude has context of older messages
            messages.Add(ChatMessage.CreateSystemMessage(
                $"[Earlier conversation summary: {existingSummary.Text}]"));
            // Only send the 10 most recent messages to keep prompt size bounded
            foreach (var m in history.TakeLast(10))
                messages.Add(RestoreChatMessage(m.ContentJson));
        }
        else
        {
            foreach (var m in history)
                messages.Add(RestoreChatMessage(m.ContentJson));
        }

        messages.Add(ChatMessage.CreateUserMessage(userMessage));

        // ── 5. Tool options ───────────────────────────────────────────────────
        var options = new ChatCompletionOptions();
        foreach (var tool in ToolDefinitions.All)
            options.Tools.Add(tool);

        // ── 6. Streaming + tool-call loop ─────────────────────────────────────
        // The AI may want to call tools and then continue. We loop until it
        // finishes with a plain "stop" (no more tool calls).
        var assistantText = new StringBuilder();

        var keepLooping = true;
        while (keepLooping)
        {
            keepLooping = false;
            var toolAccumulators = new Dictionary<int, ToolCallAccumulator>();

            await foreach (var update in _chatClient.CompleteChatStreamingAsync(
                messages, options, cancellationToken))
            {
                // ── text coming in → yield immediately to the SSE caller ──────
                foreach (var part in update.ContentUpdate)
                {
                    if (!string.IsNullOrEmpty(part.Text))
                    {
                        assistantText.Append(part.Text);
                        yield return new StreamChunk("text", part.Text);
                    }
                }

                // ── tool call fragments — accumulate across many tiny updates ─
                foreach (var tc in update.ToolCallUpdates)
                {
                    if (!toolAccumulators.TryGetValue(tc.Index, out var acc))
                    {
                        acc = new ToolCallAccumulator(
                            tc.ToolCallId ?? string.Empty,
                            tc.FunctionName ?? string.Empty);
                        toolAccumulators[tc.Index] = acc;
                    }
                    acc.Arguments.Append(tc.FunctionArgumentsUpdate);
                }

                // ── AI finished this turn wanting tools ───────────────────────
                if (update.FinishReason == ChatFinishReason.ToolCalls)
                {
                    // Tell the API what the assistant was about to call
                    var callList = toolAccumulators.Values
                        .Select(a => ChatToolCall.CreateFunctionToolCall(
                            a.Id, a.Name, BinaryData.FromString(a.Arguments.ToString())))
                        .ToList();

                    messages.Add(ChatMessage.CreateAssistantMessage(callList));

                    // Persist the assistant tool-call message so future turns can
                    // replay the full sequence: assistant(tool_calls) → tool(result)
                    await PersistMessageAsync(
                        conversationId, "assistant_tool_calls",
                        JsonSerializer.Serialize(new
                        {
                            role = "assistant_tool_calls",
                            tool_calls = callList.Select(c => new
                            {
                                id = c.Id,
                                name = c.FunctionName,
                                arguments = c.FunctionArguments.ToString()
                            })
                        }),
                        isHidden: true,
                        cancellationToken);

                    // Execute each requested tool, stream progress, add results
                    foreach (var acc in toolAccumulators.Values)
                    {
                        yield return new StreamChunk("tool_start", acc.Name);

                        var result = await ExecuteToolAsync(
                            acc.Name, acc.Arguments.ToString(), conversationId, cancellationToken);

                        yield return new StreamChunk("tool_end", result);

                        messages.Add(ChatMessage.CreateToolMessage(acc.Id, result));

                        // Also persist tool result as a hidden message so
                        // future turns have full context
                        await PersistMessageAsync(
                            conversationId, "tool",
                            JsonSerializer.Serialize(new
                            {
                                role = "tool",
                                tool_call_id = acc.Id,
                                content = result
                            }),
                            
                            isHidden: true,
                            cancellationToken);
                    }

                    keepLooping = true; // go back for the AI's final answer
                }
            }
        }

        // ── 7. Save assistant reply ───────────────────────────────────────────   
        await PersistMessageAsync(
            conversationId, "assistant",
            JsonSerializer.Serialize(new { role = "assistant", text = assistantText.ToString() }),
            isHidden: false,
            cancellationToken);

        // ── 8. Update conversation timestamp ─────────────────────────────────
        var conversation = await _db.Conversations
            .FirstOrDefaultAsync(c => c.Id == conversationId, cancellationToken);

        if (conversation is not null)
        {
            conversation.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
        }

        yield return new StreamChunk("done", null);
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private async Task PersistMessageAsync(
        Guid conversationId,
        string role,
        string contentJson,
        bool isHidden,
        CancellationToken ct)
    {
        _db.Messages.Add(new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = conversationId,
            Role = role,
            ContentJson = contentJson,
            IsHidden = isHidden,
            CreatedAt = DateTime.UtcNow,
        });
        await _db.SaveChangesAsync(ct);
    }

    private static ChatMessage RestoreChatMessage(string contentJson)
    {
        using var doc = JsonDocument.Parse(contentJson);
        var root = doc.RootElement;
        var role = root.GetProperty("role").GetString();

        return role switch
        {
            "user" => ChatMessage.CreateUserMessage(
                root.GetProperty("text").GetString() ?? string.Empty),

            "assistant" => ChatMessage.CreateAssistantMessage(
                root.GetProperty("text").GetString() ?? string.Empty),

            "tool" => ChatMessage.CreateToolMessage(
                root.GetProperty("tool_call_id").GetString()!,
                root.GetProperty("content").GetString()!),

            "assistant_tool_calls" => ChatMessage.CreateAssistantMessage(
                root.GetProperty("tool_calls").EnumerateArray()
                    .Select(tc => ChatToolCall.CreateFunctionToolCall(
                        tc.GetProperty("id").GetString()!,
                        tc.GetProperty("name").GetString()!,
                        BinaryData.FromString(tc.GetProperty("arguments").GetString()!)))
                    .ToList()),

            _ => ChatMessage.CreateUserMessage(string.Empty)
        };
    }

    private async Task<string> ExecuteToolAsync(
        string name, string arguments, Guid conversationId, CancellationToken ct)
    {
        using var doc = JsonDocument.Parse(arguments);
        var args = doc.RootElement;

        return name switch
        {
            "get_weather" => await _weather.GetWeatherAsync(
                args.GetProperty("location").GetString() ?? string.Empty, ct),

            "get_exchange_rate" => await _exchangeRate.GetExchangeRateAsync(
                args.GetProperty("from").GetString() ?? string.Empty,
                args.GetProperty("to").GetString() ?? string.Empty,
                args.TryGetProperty("amount", out var amountEl) ? amountEl.GetDouble() : 1.0,
                ct),

            "get_visa_requirements" => await _visa.GetVisaRequirementsAsync(
                args.GetProperty("passport_country").GetString() ?? string.Empty,
                args.GetProperty("destination_country").GetString() ?? string.Empty,
                ct),

            "update_trip_plan" => await _tripPlan.UpdateAsync(
                conversationId, arguments, ct),

            _ => $"[Tool '{name}' is not yet implemented]"
        };
    }

    // ── Summarization ─────────────────────────────────────────────────────────

    private async Task<string> SummarizeAsync(List<Message> messages, CancellationToken ct)
    {
        var transcript = new StringBuilder();
        foreach (var m in messages)
        {
            if (m.Role is not ("user" or "assistant")) continue;
            using var doc = JsonDocument.Parse(m.ContentJson);
            var text = doc.RootElement.GetProperty("text").GetString() ?? string.Empty;
            transcript.AppendLine($"{m.Role}: {text}");
        }

        var prompt = $"""
            Summarize the following travel advisor conversation in 3-5 sentences.
            Focus on key traveler details: destination, dates, budget, interests, and any specific plans or concerns mentioned.
            Be concise and factual — this summary will be used as context in future conversations.

            Conversation:
            {transcript}
            """;

        var response = await _summaryClient.CompleteChatAsync(
            [ChatMessage.CreateUserMessage(prompt)], cancellationToken: ct);

        return response.Value.Content[0].Text;
    }

    // ── Nested accumulator ────────────────────────────────────────────────────
    // Tool call arguments arrive in many tiny fragments during streaming.
    // This class collects them into a single complete JSON string.
    private sealed class ToolCallAccumulator(string id, string name)
    {
        public string Id { get; } = id;
        public string Name { get; } = name;
        public StringBuilder Arguments { get; } = new();
    }
}
