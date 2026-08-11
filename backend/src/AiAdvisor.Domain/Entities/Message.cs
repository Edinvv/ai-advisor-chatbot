namespace AiAdvisor.Domain.Entities;

public class Message
{
    public Guid Id { get; set; }
    public Guid ConversationId { get; set; }

    /// <summary>
    /// "user" or "assistant". Tool-result messages also use "user" (OpenAI format).
    /// </summary>
    public string Role { get; set; } = string.Empty;

    /// <summary>
    /// Full OpenAI message content serialised as JSON. For a plain user message this is
    /// just the text; for assistant turns it includes any tool_calls; for tool results
    /// it holds the tool_call_id and result content.
    /// </summary>
    public string ContentJson { get; set; } = string.Empty;

    /// <summary>
    /// True for synthetic tool-result messages — they're needed for API replay
    /// but should not appear in the chat UI.
    /// </summary>
    public bool IsHidden { get; set; }

    public DateTime CreatedAt { get; set; }

    // Navigation property
    public Conversation Conversation { get; set; } = null!;
}
